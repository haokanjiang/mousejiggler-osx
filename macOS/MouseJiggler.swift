import Carbon.HIToolbox
import AppKit
import ApplicationServices
import Combine
import IOKit.pwr_mgt
import SwiftUI

enum JiggleMode: String, CaseIterable, Identifiable {
    case normal, zen, circle, linear

    var id: Self { self }
    var title: String { NSLocalizedString(rawValue, comment: "Movement mode") }

    var offsets: [CGPoint] {
        switch self {
        case .normal: return [CGPoint(x: 4, y: 4), CGPoint(x: -4, y: -4)]
        case .zen: return []
        case .circle:
            return [(3, 2), (2, 3), (-2, 3), (-3, 2), (-3, -2), (-2, -3), (2, -3), (3, -2)]
                .map { CGPoint(x: $0.0, y: $0.1) }
        case .linear: return [CGPoint(x: 4, y: 0), CGPoint(x: -4, y: 0)]
        }
    }
}

@MainActor
final class Jiggler: ObservableObject {
    @Published private(set) var enabled = false
    @Published private(set) var error: String?
    @Published private(set) var accessibilityGranted = AXIsProcessTrusted()
    @Published private(set) var postEventBlocked = false

    weak var panelWindow: NSWindow?
    @Published private(set) var lastMovement: Date?
    private var timer: Timer?
    private var assertion: IOPMAssertionID = 0
    private var step = 0
    private var previousLocation: CGPoint?

    @Published private(set) var interval = JiggleInterval()
    @Published private(set) var paused = false
    @Published var shortcutUnavailable = false
    private var locked = (CGSessionCopyCurrentDictionary() as? [String: Any])?["CGSSessionScreenIsLocked"] as? Bool ?? false
    private var inactive = false
    private var mode: JiggleMode {
        JiggleMode(rawValue: defaults.string(forKey: "mode") ?? "") ?? .normal
    }

    func sessionChanged(locked: Bool? = nil, inactive: Bool? = nil, wake: Bool = false) {
        if let locked { self.locked = locked }
        if let inactive { self.inactive = inactive }
        if enabled { configure(true, restart: wake) }
    }

    func configure(_ requested: Bool, restart: Bool = false) {
        error = nil
        postEventBlocked = false
        guard requested else { stop(); return }
        refreshPermission()
        guard accessibilityGranted else { return }
        let oldMaximum = interval.maximum
        interval.setMaximum(defaults.integer(forKey: "seconds"))
        if (locked || inactive) && defaults.bool(forKey: "respectLockedState") {
            releaseSession()
            paused = true
            enabled = true
            return
        }
        paused = false
        if mode != .zen && !CGPreflightPostEventAccess() {
            stop()
            postEventBlocked = true
            return
        }

        // Changing settings keeps the existing assertion and running state.
        if assertion == 0 {
            let result = IOPMAssertionCreateWithName(
                kIOPMAssertionTypePreventUserIdleDisplaySleep as CFString,
                IOPMAssertionLevel(kIOPMAssertionLevelOn),
                "Mouse Jiggler session" as CFString,
                &assertion
            )
            guard result == kIOReturnSuccess else {
                assertion = 0
                stop()
                error = NSLocalizedString("macOS could not start the keep-awake session.", comment: "")
                return
            }

            self.enabled = true
        }
        if mode == .zen {
            lastMovement = nil
            timer?.invalidate()
            timer = nil
        } else if timer == nil || restart || oldMaximum != interval.maximum {
            timer?.invalidate()
            previousLocation = CGEvent(source: nil)?.location
            schedule()
        }
    }

    func stop() {
        releaseSession()
        paused = false
        enabled = false
    }

    private func releaseSession() {
        timer?.invalidate()
        timer = nil
        if assertion != 0 {
            IOPMAssertionRelease(assertion)
            assertion = 0
        }
        step = 0
        previousLocation = nil
        lastMovement = nil
    }

    func refreshPermission() {
        let granted = AXIsProcessTrusted()
        if accessibilityGranted != granted {
            accessibilityGranted = granted
        }
        if !granted {
            if enabled { stop() }
            if error != nil { error = nil }
        }
        if postEventBlocked && (!granted || CGPreflightPostEventAccess()) {
            postEventBlocked = false
        }
    }

    func requestAccessibilityAccess() {
        let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true]
        _ = AXIsProcessTrustedWithOptions(options as CFDictionary)
        refreshPermission()
    }

    func openAccessibilitySettings() {
        let legacy = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility")
        let modern = URL(string: "x-apple.systempreferences:com.apple.settings.PrivacySecurity.extension?path=Privacy_Accessibility")
        if let legacy, NSWorkspace.shared.open(legacy) {
            return
        }
        if let modern {
            NSWorkspace.shared.open(modern)
        }
    }

    private func schedule() {
        let delay = Double(interval.current)
        let nextTick = Timer(timeInterval: delay, repeats: false) { [weak self] tick in
            MainActor.assumeIsolated {
                guard let self, self.timer === tick else { return }
                self.refreshPermission()
                guard self.accessibilityGranted else { return }
                guard CGPreflightPostEventAccess() else {
                    self.stop()
                    self.postEventBlocked = true
                    return
                }
                let moved = self.movePointer(mode: self.mode, distance: min(120, max(1, defaults.integer(forKey: "distance"))))
                self.interval.afterTick(moved: moved, random: defaults.bool(forKey: "randomInterval"))
                self.schedule()
            }
        }
        timer = nextTick
        RunLoop.main.add(nextTick, forMode: .common)
    }

    private func movePointer(mode: JiggleMode, distance: Int) -> Bool {
        guard let location = CGEvent(source: nil)?.location else { return false }
        let stationary = location == previousLocation
        previousLocation = location
        // Keep the stop control reachable even at the shortest interval.
        if let window = panelWindow, window.isVisible,
           window.frame.contains(NSEvent.mouseLocation) { return false }
        guard stationary,
              !CGEventSource.buttonState(.combinedSessionState, button: .left),
              !CGEventSource.buttonState(.combinedSessionState, button: .right),
              !CGEventSource.buttonState(.combinedSessionState, button: .center) else { return false }

        let offsets = mode.offsets
        guard !offsets.isEmpty else { return false }
        if step >= offsets.count { step = 0 }
        let offset = offsets[step]
        let target = CGPoint(x: location.x + offset.x * CGFloat(distance),
                             y: location.y + offset.y * CGFloat(distance))
        guard let event = CGEvent(mouseEventSource: nil, mouseType: .mouseMoved,
                                  mouseCursorPosition: target, mouseButton: .left) else { return false }
        // Posting is asynchronous. An immediate read can still return the old
        // position, making the next tick mistake our own move for user input.
        previousLocation = target
        event.post(tap: .cghidEventTap)
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.08) { [weak self] in
            guard let self, self.timer != nil, self.previousLocation == target,
                  CGEvent(source: nil)?.location == target else { return }
            self.lastMovement = Date()
        }
        step = (step + 1) % offsets.count
        return true
    }
}

struct ControlPanel: View {
    static let panelWidth: CGFloat = 280
    static let pointerSymbol = "cursorarrow"

    @ObservedObject var jiggler: Jiggler
    @AppStorage("respectLockedState") private var respectLock = false
    @AppStorage("minimizeOnStartup") private var minimized = false
    @AppStorage("mode") private var mode = JiggleMode.normal
    @AppStorage("seconds") private var seconds = 60
    @AppStorage("distance") private var distance = 1
    @AppStorage("randomInterval") private var random = false

    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.accessibilityReduceTransparency) private var reduceTransparency

    private var copper: Color {
        colorScheme == .dark
            ? Color(red: 0.85, green: 0.56, blue: 0.32)
            : Color(red: 0.65, green: 0.29, blue: 0.14)
    }

    private var statusTitle: String {
        if !jiggler.accessibilityGranted {
            return NSLocalizedString("Needs access", comment: "")
        }
        if jiggler.paused { return NSLocalizedString("Paused", comment: "") }
        return jiggler.enabled
            ? NSLocalizedString("Jiggling active", comment: "")
            : NSLocalizedString("Idle", comment: "")
    }

    private var statusDetail: String {
        if !jiggler.accessibilityGranted {
            return NSLocalizedString("Enable Accessibility to continue", comment: "")
        }
        if jiggler.paused { return NSLocalizedString("Paused while locked", comment: "") }
        guard jiggler.enabled else {
            return NSLocalizedString("System can sleep", comment: "")
        }
        if mode == .zen {
            return NSLocalizedString("Display stays awake", comment: "")
        }
        if random {
            return String(format: NSLocalizedString("This interval: %d s · 1–%d s", comment: ""), jiggler.interval.current, seconds)
        }
        return String(format: NSLocalizedString("Every %d seconds", comment: ""), seconds)
    }

    private func updateActiveSession() {
        if jiggler.enabled { jiggler.configure(true) }
    }

    private var statusCard: some View {
        HStack(spacing: 8) {
            Image(systemName: Self.pointerSymbol)
                .font(.system(size: 22, weight: .medium))
                .foregroundStyle(jiggler.enabled ? copper : .secondary)
                .frame(width: 36, height: 36)
                .accessibilityHidden(true)

            VStack(alignment: .leading, spacing: 2) {
                HStack(spacing: 4) {
                    Text(statusTitle).font(.headline)
                    Spacer(minLength: 0)
                    if let time = jiggler.lastMovement, mode != .zen {
                        Text(time, format: .dateTime.hour().minute().second())
                            .font(.caption.monospacedDigit())
                            .foregroundStyle(.secondary)
                            .help(Text("Last confirmed movement"))
                    }
                }
                Text(statusDetail)
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
            }
            Spacer(minLength: 0)
        }
        .padding(.vertical, 8)
        .padding(.horizontal, 10)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background { statusCardBackground }
    }

    private var statusCardBackground: some View {
        let shape = RoundedRectangle(cornerRadius: 12, style: .continuous)
        return ZStack {
            if reduceTransparency {
                shape.fill(Color(nsColor: .controlBackgroundColor))
            } else {
                shape.fill(.ultraThinMaterial)
            }
            shape.fill(copper.opacity(0.025))
        }
    }

    private var accessPrompt: some View {
        VStack(alignment: .leading, spacing: 8) {
            Text("Allow Mouse Jiggler in Privacy & Security → Accessibility to unlock its controls.")
                .font(.caption)
                .foregroundStyle(.secondary)
                .fixedSize(horizontal: false, vertical: true)
            Button("Grant Accessibility Access") { jiggler.requestAccessibilityAccess() }
                .buttonStyle(.borderedProminent)
            Button("Open Accessibility Settings") { jiggler.openAccessibilitySettings() }
                .buttonStyle(.menuRow)
        }
    }

    @ViewBuilder
    private var errorBanner: some View {
        if jiggler.postEventBlocked {
            VStack(alignment: .leading, spacing: 6) {
                Text("Accessibility is enabled, but macOS is blocking mouse events.")
                    .font(.caption)
                    .fixedSize(horizontal: false, vertical: true)
                Button("Request Mouse Event Access") { _ = CGRequestPostEventAccess() }
                Button("Open Accessibility Settings") { jiggler.openAccessibilitySettings() }
            }
        } else if let error = jiggler.error {
            Label(error, systemImage: "exclamationmark.triangle.fill")
                .font(.caption)
                .foregroundStyle(.orange)
        }
    }

    private var modeRow: some View {
        HStack(spacing: 8) {
            Text("Mode")
            Spacer(minLength: 8)
            Picker("Mode", selection: $mode) {
                ForEach(JiggleMode.allCases) { Text($0.title).tag($0) }
            }
            .labelsHidden()
            .pickerStyle(.menu)
            .controlSize(.small)
            .fixedSize()
            .accessibilityLabel(Text("Mode"))
        }
    }

    private var intervalRow: some View {
        HStack(spacing: 8) {
            Text("Interval")
            Spacer(minLength: 8)
            HStack(spacing: 6) {
                TextField("Interval", value: $seconds, format: .number.grouping(.never))
                    .labelsHidden()
                    .accessibilityLabel(Text("Interval"))
                    .multilineTextAlignment(.trailing)
                    .monospacedDigit()
                    .frame(width: 62)
                    .textFieldStyle(.roundedBorder)
                    .controlSize(.small)
                Text("s")
                    .foregroundStyle(.secondary)
                    .frame(width: 16, alignment: .trailing)
            }
        }
    }

    private var distanceRow: some View {
        HStack(spacing: 8) {
            Text("Distance")
            Spacer(minLength: 8)
            HStack(spacing: 6) {
                TextField("Distance", value: $distance, format: .number.grouping(.never))
                    .labelsHidden()
                    .accessibilityLabel(Text("Distance"))
                    .multilineTextAlignment(.trailing)
                    .monospacedDigit()
                    .frame(width: 62)
                    .textFieldStyle(.roundedBorder)
                    .controlSize(.small)
                Text("×")
                    .foregroundStyle(.secondary)
                    .frame(width: 16, alignment: .trailing)
            }
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            statusCard
            Divider()

            if jiggler.accessibilityGranted {
                errorBanner
                Toggle("Jiggling", isOn: Binding(
                    get: { jiggler.enabled },
                    set: { jiggler.configure($0) }
                ))
                .toggleStyle(PanelSwitchStyle(accent: copper))

                modeRow
                if mode == .zen {
                    Text("Keeps the display awake without moving the pointer.")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .fixedSize(horizontal: false, vertical: true)
                } else {
                    intervalRow
                    distanceRow
                    Toggle("Random interval", isOn: $random)
                        .toggleStyle(PanelSwitchStyle(accent: copper))
                }
                Toggle("Pause while locked", isOn: $respectLock)
                    .toggleStyle(PanelSwitchStyle(accent: copper))
                Toggle("Start minimized", isOn: $minimized)
                    .toggleStyle(PanelSwitchStyle(accent: copper))
                if jiggler.shortcutUnavailable {
                    Text("Control-Shift-J is unavailable").font(.caption).foregroundStyle(.secondary)
                }
            } else {
                accessPrompt
            }

            Divider()
            Button { NSApp.terminate(nil) } label: { Text("Quit Mouse Jiggler") }
                .buttonStyle(.menuRow)
                .keyboardShortcut("q", modifiers: .command)
        }
        .font(.body)
        .tint(copper)
        .padding(14)
        .frame(width: Self.panelWidth, alignment: .leading)
        .fixedSize(horizontal: false, vertical: true)
        .background { panelBackground }
        .onChange(of: mode) { _ in updateActiveSession() }
        .onChange(of: seconds) { value in
            let clamped = min(10800, max(1, value))
            if value == clamped { updateActiveSession() } else { seconds = clamped }
        }
        .onChange(of: distance) { value in
            let clamped = min(120, max(1, value))
            if value == clamped { updateActiveSession() } else { distance = clamped }
        }
        .onChange(of: respectLock) { _ in updateActiveSession() }
        .onChange(of: random) { _ in updateActiveSession() }
        .task {
            while !Task.isCancelled {
                jiggler.refreshPermission()
                do { try await Task.sleep(for: .seconds(1)) } catch { return }
            }
        }
    }

    private var panelBackground: some View {
        Group {
            if reduceTransparency {
                Color(nsColor: .windowBackgroundColor)
            } else {
                ZStack {
                    BehindWindowFrost()
                    (colorScheme == .dark ? Color.black : Color.white)
                        .opacity(colorScheme == .dark ? 0.28 : 0.34)
                    RadialGradient(
                        colors: [copper.opacity(0.04), .clear],
                        center: .top,
                        startRadius: 0,
                        endRadius: 260
                    )
                }
            }
        }
    }
}

// A single hit target and a single source of truth, including rejected starts.
private struct PanelSwitchStyle: ToggleStyle {
    let accent: Color

    func makeBody(configuration: Configuration) -> some View {
        Button {
            configuration.isOn.toggle()
        } label: {
            HStack(spacing: 8) {
                configuration.label
                Spacer(minLength: 8)
                Capsule()
                    .fill(configuration.isOn ? accent : Color.secondary.opacity(0.5))
                    .frame(width: 36, height: 20)
                    .overlay(alignment: configuration.isOn ? .trailing : .leading) {
                        Circle().fill(.white).frame(width: 16, height: 16).padding(2)
                    }
                    .accessibilityHidden(true)
            }
            .frame(minHeight: 24)
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .accessibilityRepresentation {
            Toggle(isOn: configuration.$isOn) { configuration.label }
                .toggleStyle(.switch)
        }
    }
}

struct BehindWindowFrost: NSViewRepresentable {
    func makeNSView(context: Context) -> NSVisualEffectView {
        let view = NSVisualEffectView()
        view.material = .underWindowBackground
        view.blendingMode = .behindWindow
        view.state = .active
        return view
    }

    func updateNSView(_ view: NSVisualEffectView, context: Context) {}
}

private struct MenuRowButtonStyle: ButtonStyle {
    @State private var hovered = false

    func makeBody(configuration: Configuration) -> some View {
        MenuRow(configuration: configuration, hovered: hovered)
            .onHover { hovered = $0 }
    }

    private struct MenuRow: View {
        let configuration: ButtonStyleConfiguration
        let hovered: Bool

        var body: some View {
            configuration.label
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(.vertical, 5)
                .padding(.horizontal, 8)
                .background(
                    RoundedRectangle(cornerRadius: 6, style: .continuous)
                        .fill(Color.primary.opacity(configuration.isPressed ? 0.14 : hovered ? 0.10 : 0))
                )
                .contentShape(Rectangle())
        }
    }
}

private extension ButtonStyle where Self == MenuRowButtonStyle {
    static var menuRow: MenuRowButtonStyle { MenuRowButtonStyle() }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private let jiggler = Jiggler()
    private let popover = NSPopover()
    private var statusItem: NSStatusItem?
    private var statusObserver: AnyCancellable?
    private var accessibilityObserver: AnyCancellable?
    private var permissionRefresh: Task<Void, Never>?

    private lazy var accessWindow = AccessWindow(jiggler: jiggler) { [weak self] in
        self?.togglePanel()
    }
    private var observers = Set<AnyCancellable>()
    private var hotKey: EventHotKeyRef?
    private var handler: EventHandlerRef?

    private func observeSession() {
        NotificationCenter.default.publisher(for: NSApplication.didBecomeActiveNotification)
            .sink { [weak self] _ in self?.jiggler.refreshPermission() }.store(in: &observers)
        jiggler.$accessibilityGranted.removeDuplicates().dropFirst().receive(on: RunLoop.main)
            .sink { [weak self] granted in
                guard let self, !granted, self.popover.isShown else { return }
                self.popover.performClose(nil)
                self.accessWindow.show()
            }.store(in: &observers)
        let center = DistributedNotificationCenter.default()
        let workspace = NSWorkspace.shared.notificationCenter
        center.publisher(for: statusRequest).receive(on: RunLoop.main)
            .sink { [weak self] request in
                guard let self, let id = request.object as? String, UUID(uuidString: id) != nil else { return }
                self.jiggler.refreshPermission()
                let status: [String: Any] = [
                    "Accessibility": self.jiggler.accessibilityGranted,
                    "Mouse events": CGPreflightPostEventAccess()
                ]
                center.postNotificationName(statusReply, object: id, userInfo: status, deliverImmediately: true)
            }.store(in: &observers)
        center.publisher(for: stopNotification).receive(on: RunLoop.main)
            .sink { [weak self] _ in self?.jiggler.configure(false) }.store(in: &observers)
        for locked in [true, false] {
            let name = locked ? "com.apple.screenIsLocked" : "com.apple.screenIsUnlocked"
            center.publisher(for: Notification.Name(name)).receive(on: RunLoop.main)
                .sink { [weak self] _ in self?.jiggler.sessionChanged(locked: locked) }.store(in: &observers)
            workspace.publisher(for: locked ? NSWorkspace.sessionDidResignActiveNotification : NSWorkspace.sessionDidBecomeActiveNotification)
                .receive(on: RunLoop.main)
                .sink { [weak self] _ in self?.jiggler.sessionChanged(inactive: locked) }.store(in: &observers)
        }
        workspace.publisher(for: NSWorkspace.didWakeNotification).receive(on: RunLoop.main)
            .sink { [weak self] _ in self?.jiggler.sessionChanged(wake: true) }.store(in: &observers)
    }

    private func registerShortcut() {
        var event = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let result = InstallEventHandler(GetApplicationEventTarget(), { _, _, _ in
            MainActor.assumeIsolated { (NSApp.delegate as? AppDelegate)?.toggleSession() }
            return noErr
        }, 1, &event, nil, &handler)
        let keyID = EventHotKeyID(signature: 0x4D4A474C, id: 1)
        if result != noErr || RegisterEventHotKey(UInt32(kVK_ANSI_J), UInt32(controlKey | shiftKey),
                                                  keyID, GetApplicationEventTarget(), 0, &hotKey) != noErr {
            jiggler.shortcutUnavailable = true
        }
    }

    @objc private func toggleSession() {
        jiggler.configure(!jiggler.enabled)
        if !popover.isShown && (!jiggler.accessibilityGranted || jiggler.postEventBlocked || jiggler.error != nil) {
            togglePanel()
        }
    }

    @objc private func showAbout() {
        NSApp.activate(ignoringOtherApps: true)
        NSApp.orderFrontStandardAboutPanel(nil)
    }

    @objc private func statusClick() {
        guard NSApp.currentEvent?.type == .rightMouseUp, let button = statusItem?.button else {
            togglePanel()
            return
        }
        popover.performClose(nil)
        jiggler.refreshPermission()
        let menu = NSMenu()
        func add(_ title: String, _ action: Selector) {
            menu.addItem(withTitle: NSLocalizedString(title, comment: ""), action: action, keyEquivalent: "").target = self
        }
        add("Open Mouse Jiggler", #selector(togglePanel))
        if jiggler.accessibilityGranted {
            add(jiggler.enabled ? "Stop Jiggling" : "Start Jiggling", #selector(toggleSession))
            add("About Mouse Jiggler", #selector(showAbout))
        }
        menu.addItem(.separator())
        menu.addItem(withTitle: NSLocalizedString("Quit Mouse Jiggler", comment: ""),
                     action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q").target = NSApp
        menu.popUp(positioning: nil, at: NSPoint(x: 0, y: button.bounds.minY), in: button)
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        accessibilityObserver = DistributedNotificationCenter.default()
            .publisher(for: Notification.Name("com.apple.accessibility.api"))
            .receive(on: RunLoop.main)
            .sink { [weak self] _ in
                guard let self else { return }
                self.jiggler.refreshPermission()
                self.permissionRefresh?.cancel()
                self.permissionRefresh = Task { @MainActor [weak self] in
                    try? await Task.sleep(for: .milliseconds(300))
                    guard !Task.isCancelled else { return }
                    self?.jiggler.refreshPermission()
                }
            }

        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        statusItem = item
        statusObserver = jiggler.$enabled.sink { [weak item] enabled in
            let symbol = ControlPanel.pointerSymbol
            let status = NSLocalizedString(enabled ? "Jiggling active" : "Jiggling off", comment: "")
            let description = "Mouse Jiggler · \(status)"
            item?.button?.image = NSImage(systemSymbolName: symbol, accessibilityDescription: description)
            item?.button?.toolTip = description
        }
        item.button?.target = self
        item.button?.action = #selector(statusClick)
        item.button?.sendAction(on: [.leftMouseUp, .rightMouseUp])
        popover.behavior = .transient
        popover.animates = false
        observeSession()
        registerShortcut()
        if start { jiggler.configure(true) }
        if !jiggler.accessibilityGranted || showSettings || !defaults.bool(forKey: "minimizeOnStartup") || (start && !jiggler.enabled) {
            togglePanel()
        }
    }

    private func preparePanel() {
        let host = NSHostingController(rootView: ControlPanel(jiggler: jiggler))
        if #available(macOS 13.3, *) {
            host.safeAreaRegions = []
        }
        host.sizingOptions = [.preferredContentSize]
        let size = host.view.fittingSize
        host.preferredContentSize = size
        popover.contentViewController = host
        popover.contentSize = size
    }

    @objc private func togglePanel() {
        guard let button = statusItem?.button else { return }
        if popover.isShown {
            popover.performClose(nil)
        } else {
            jiggler.refreshPermission()
            guard jiggler.accessibilityGranted else {
                accessWindow.show()
                return
            }
            preparePanel()
            popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
            if let window = popover.contentViewController?.view.window {
                jiggler.panelWindow = window
                window.makeKey()
                window.makeFirstResponder(nil)
            }
        }
    }

    func applicationWillTerminate(_ notification: Notification) {
        if let hotKey { UnregisterEventHotKey(hotKey) }
        if let handler { RemoveEventHandler(handler) }
        jiggler.stop()
    }
}

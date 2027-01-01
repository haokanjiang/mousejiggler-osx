import AppKit
import SwiftUI

@MainActor
final class AccessWindow: NSObject, NSWindowDelegate {
    private let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 520, height: 400),
                                  styleMask: [.titled, .closable, .fullSizeContentView],
                                  backing: .buffered, defer: false)
    private var poll: Timer?
    private let jiggler: Jiggler

    init(jiggler: Jiggler, openPanel: @escaping () -> Void) {
        self.jiggler = jiggler
        super.init()
        window.title = NSLocalizedString("Welcome to Mouse Jiggler", comment: "")
        window.titleVisibility = .hidden
        window.titlebarAppearsTransparent = true
        window.titlebarSeparatorStyle = .none
        window.isMovableByWindowBackground = true
        window.isReleasedWhenClosed = false
        window.delegate = self
        let host = NSHostingController(rootView: AccessView(jiggler: jiggler, finish: { [weak self] in
            self?.window.close()
            openPanel()
        }, dismiss: { [weak self] in self?.window.close() }))
        if #available(macOS 13.3, *) { host.safeAreaRegions = [] }
        host.sizingOptions = [.preferredContentSize]
        window.contentViewController = host
        window.setContentSize(host.view.fittingSize)
        window.center()
    }

    func show() {
        jiggler.refreshPermission()
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        guard poll == nil else { return }
        poll = Timer.scheduledTimer(withTimeInterval: 1, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.jiggler.refreshPermission() }
        }
    }

    func windowWillClose(_ notification: Notification) {
        poll?.invalidate()
        poll = nil
    }
}

private struct AccessView: View {
    @ObservedObject var jiggler: Jiggler
    let finish: () -> Void
    let dismiss: () -> Void
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var appeared = false
    private var granted: Bool { jiggler.accessibilityGranted }

    var body: some View {
        VStack(spacing: 0) {
            Image(systemName: ControlPanel.pointerSymbol)
                .font(.system(size: 54, weight: .light))
                .foregroundStyle(.linearGradient(colors: [.cyan, .blue], startPoint: .topLeading, endPoint: .bottomTrailing))
                .frame(width: 84, height: 84)
                .background(Circle().fill(.cyan.opacity(0.2)).blur(radius: 26))
                .scaleEffect(appeared || reduceMotion ? 1 : 0.8)
                .onAppear { withAnimation(reduceMotion ? nil : .spring()) { appeared = true } }
                .accessibilityHidden(true)
                .padding(.bottom, 10)
            Text("Welcome to Mouse Jiggler").font(.system(size: 26, weight: .bold, design: .rounded))
            Text("Keep your display awake").font(.title3).foregroundStyle(.secondary).padding(.top, 6)
            permissionCard.padding(.top, 22)
            HStack {
                if granted {
                    Label("Access granted", systemImage: "checkmark.circle").foregroundStyle(.green)
                } else {
                    Button("Open Accessibility Settings") { jiggler.openAccessibilitySettings() }
                        .buttonStyle(.link)
                }
                Spacer()
                if granted {
                    Button("Open Mouse Jiggler", action: finish)
                        .buttonStyle(.borderedProminent).keyboardShortcut(.defaultAction)
                } else {
                    Button("Not Now", action: dismiss).keyboardShortcut(.cancelAction)
                }
            }
            .controlSize(.large).padding(.top, 22)
        }
        .padding(.horizontal, 28).padding(.top, 34).padding(.bottom, 24)
        .frame(width: 520).fixedSize(horizontal: false, vertical: true)
        .background { BehindWindowFrost().ignoresSafeArea() }
        .animation(reduceMotion ? nil : .spring(response: 0.45, dampingFraction: 0.82), value: granted)
    }

    private var permissionCard: some View {
        HStack(spacing: 14) {
            Image(systemName: "accessibility").font(.title).foregroundStyle(.blue)
                .frame(width: 42, height: 42).background(.blue.opacity(0.12), in: Circle())
                .accessibilityHidden(true)
            VStack(alignment: .leading, spacing: 4) {
                HStack(spacing: 6) {
                    Text("Accessibility").font(.headline)
                    Text("Required").font(.caption2.weight(.semibold)).foregroundStyle(.secondary)
                        .padding(.horizontal, 6).padding(.vertical, 1)
                        .background(Color.primary.opacity(0.08), in: Capsule())
                }
                Text("Allows Mouse Jiggler to move the pointer when you are idle.")
                    .font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
            }.frame(maxWidth: .infinity, alignment: .leading)
            ZStack {
                if granted {
                    Image(systemName: "checkmark.circle.fill").font(.system(size: 30, weight: .semibold))
                        .foregroundStyle(.green).accessibilityLabel(Text("Access granted"))
                        .transition(.scale(scale: 0.4).combined(with: .opacity))
                } else {
                    Button("Grant Access") { jiggler.requestAccessibilityAccess() }
                        .buttonStyle(.borderedProminent).controlSize(.large)
                }
            }.frame(width: 120, alignment: .trailing)
        }
        .padding(.vertical, 16).padding(.horizontal, 18)
        .modifier(PermissionSurface(granted: granted))
    }
}

private struct PermissionSurface: ViewModifier {
    let granted: Bool
    func body(content: Content) -> some View {
        let card = RoundedRectangle(cornerRadius: 22, style: .continuous)
        if #available(macOS 26, *) {
            content.glassEffect(granted ? .regular.tint(.green.opacity(0.12)) : .regular, in: card)
        } else {
            content.background(.regularMaterial, in: card)
                .background(granted ? Color.green.opacity(0.12) : .clear, in: card)
        }
    }
}

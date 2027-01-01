import AppKit
import ApplicationServices

let stopNotification = Notification.Name("org.arkanesystems.mousejiggler.stop")
let arguments = CommandLine.arguments.dropFirst()
let usage = """
Mouse Jiggler
  -j --jiggle                     Start jiggling
  -m --minimized                  Start in the menu bar
  -g --settings                   Open the panel
  -o --mode normal|zen|circle|linear
  -s --seconds 1...10800
  -d --distance 1...120
  -r --random                     Randomize after each movement
  -l --respect-locked-state       Pause on lock
  --stop-jiggling                 Stop the running session
  --permission-status             Show macOS permissions
  --version, -h, -?, --help
Boolean options accept true or false.
"""
let statusRequest = Notification.Name("org.arkanesystems.mousejiggler.statusRequest")
let statusReply = Notification.Name("org.arkanesystems.mousejiggler.statusReply")
if arguments.contains("--permission-status") {
    let center = DistributedNotificationCenter.default()
    let id = UUID().uuidString
    let observer = center.addObserver(forName: statusReply, object: id, queue: .main) { response in
        guard let ax = response.userInfo?["Accessibility"] as? Bool,
              let events = response.userInfo?["Mouse events"] as? Bool else { return }
        print("Running app\nAccessibility: \(ax)\nMouse events: \(events)")
        exit(0)
    }
    center.postNotificationName(statusRequest, object: id, userInfo: nil, deliverImmediately: true)
    RunLoop.main.run(until: Date().addingTimeInterval(1))
    center.removeObserver(observer)
    fputs("No response from the running app. Open Mouse Jiggler first.\n", stderr)
    exit(1)
}
if arguments.contains("--version") {
    print(Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "3.2.1")
    exit(0)
}
if arguments.contains(where: { ["-h", "-?", "--help"].contains($0) }) {
    print(usage)
    exit(0)
}

func invalid(_ argument: String) -> Never {
    fputs("Invalid argument: \(argument)\n\(usage)\n", stderr)
    exit(2)
}

var options = arguments
var changes: [String: Any] = [:]
var start = false
var showSettings = false
var stop = false
func flag() -> Bool {
    guard let value = options.first, let result = Bool(value.lowercased()) else { return true }
    options.removeFirst()
    return result
}
while let arg = options.popFirst() {
    switch arg {
    case "-j", "--jiggle": start = flag()
    case "-m", "--minimized": changes["minimizeOnStartup"] = flag()
    case "-g", "--settings": showSettings = flag()
    case "-r", "--random": changes["randomInterval"] = flag()
    case "-l", "--respect-locked-state": changes["respectLockedState"] = flag()
    case "--stop-jiggling": stop = flag()
    case "-o", "--mode":
        guard let value = options.popFirst(), let mode = JiggleMode(rawValue: value.lowercased()) else { invalid(arg) }
        changes["mode"] = mode.rawValue
    case "-s", "--seconds", "-d", "--distance":
        let seconds = arg == "-s" || arg == "--seconds"
        guard let raw = options.popFirst(), let value = Int(raw),
              (1...(seconds ? 10800 : 120)).contains(value) else { invalid(arg) }
        changes[seconds ? "seconds" : "distance"] = value
    default:
        if arg.hasPrefix("-psn_") { continue }
        if ["-AppleLanguages", "-AppleLocale", "-AppleInterfaceStyle"].contains(arg),
           options.popFirst() != nil { continue }
        invalid(arg)
    }
}

let identifier = Bundle.main.bundleIdentifier ?? "org.arkanesystems.mousejiggler"
let lockFile = FileManager.default.temporaryDirectory.appendingPathComponent(identifier + ".lock")
let fd = open(lockFile.path, O_RDWR | O_CREAT | O_NOFOLLOW, 0o600)
guard fd >= 0 else { perror("Mouse Jiggler"); exit(1) }
if flock(fd, LOCK_EX | LOCK_NB) != 0 {
    guard errno == EWOULDBLOCK, stop else { fputs("Mouse Jiggler is already running.\n", stderr); exit(1) }
    DistributedNotificationCenter.default().postNotificationName(stopNotification, object: nil,
                                                                 userInfo: nil, deliverImmediately: true)
    exit(0)
}
if stop { exit(1) }

let defaults = UserDefaults.standard
defaults.register(defaults: ["mode": "normal", "seconds": 60, "distance": 1])
for (key, value) in changes { defaults.set(value, forKey: key) }
MainActor.assumeIsolated {
    let app = NSApplication.shared
    let delegate = AppDelegate()
    app.setActivationPolicy(.accessory)
    app.delegate = delegate
    withExtendedLifetime(delegate) { app.run() }
}

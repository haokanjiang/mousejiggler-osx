// Mirrors MainForm.JigglePeriod and jiggleTimer_Tick on Windows.
struct JiggleInterval {
    private(set) var maximum = 60
    private(set) var current = 60

    mutating func setMaximum(_ seconds: Int) {
        let value = min(10800, max(1, seconds))
        if maximum != value {
            maximum = value
            current = value
        }
    }

    mutating func afterTick(moved: Bool, random: Bool,
                            choose: (ClosedRange<Int>) -> Int = { Int.random(in: $0) }) {
        guard moved else { return }
        current = random ? choose(1...maximum) : maximum
    }
}

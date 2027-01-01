// swiftc macOS/Interval.swift macOS/tests/main.swift -o /tmp/jiggle-interval-test
var interval = JiggleInterval()
for seconds in [1, 10, 60, 10800] {
    interval.setMaximum(seconds)
    precondition(interval.current == seconds)
    interval.afterTick(moved: false, random: true) { _ in fatalError("Skipped movement drew a delay") }
    precondition(interval.current == seconds)
    interval.afterTick(moved: true, random: true) { range in
        precondition(range == 1...seconds)
        return range.lowerBound
    }
    precondition(interval.current == 1)
    interval.setMaximum(seconds)
    interval.afterTick(moved: false, random: true)
    precondition(interval.current == 1)
    interval.afterTick(moved: true, random: true) { $0.upperBound }
    precondition(interval.current == seconds)
    for _ in 0..<1000 {
        interval.afterTick(moved: true, random: true)
        precondition((1...seconds).contains(interval.current))
    }
    interval.afterTick(moved: true, random: false)
    precondition(interval.current == seconds)
}
print("Interval tests passed")

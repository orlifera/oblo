import XCTest

final class CoreTests: XCTestCase {
    func testTheDayIsADive() {
        XCTAssertEqual(Dive.at(hour: 9).metres, 4); XCTAssertEqual(Dive.at(hour: 0).metres, Dive.at(hour: 24).metres); XCTAssertEqual(Dive.at(hour: 0).light, Dive.at(hour: 24).light)
        var last = 0.0; for h in stride(from: 9.0, through: 24, by: 0.25) { let m = Dive.at(hour: h).metres; XCTAssertGreaterThanOrEqual(m, last); last = m }
        for h in stride(from: -1.0, through: 25, by: 0.1) { let d = Dive.at(hour: h); XCTAssertTrue(Dive.range.contains(d.metres)); XCTAssertTrue((0.1...1).contains(d.light)) }
    }
    func testNoJumps() { for h in stride(from: 0.0, to: 24, by: 1 / 60.0) { XCTAssertLessThan(abs(Dive.at(hour: h).metres - Dive.at(hour: h + 1 / 60.0).metres), 0.5) } }
    func testHour() { var c = Calendar(identifier: .gregorian); c.timeZone = TimeZone(identifier: "UTC")!; XCTAssertEqual(Dive.hour(Date(timeIntervalSince1970: 3600 * 13 + 1800), c), 13.5) }
    func testStore() throws {
        let d = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString); defer { try? FileManager.default.removeItem(at: d) }
        Store(folder: d).update { $0.depth = 18 }; XCTAssertEqual(Store(folder: d).state.depth, 18)
        try Data(#"{"fish":false}"#.utf8).write(to: d.appendingPathComponent("state.json")); XCTAssertFalse(Store(folder: d).state.fish); XCTAssertTrue(Store(folder: d).state.on); XCTAssertNil(Store(folder: d).state.depth)
    }
}

import Foundation

struct AppState: Codable, Equatable {
    var on = true
    /// nil follows the day.
    var depth: Double?
    var fish = true, gauge = false, still = true
    init() {}
    init(from d: Decoder) throws {
        let c = try d.container(keyedBy: CodingKeys.self), o = AppState()
        on = try c.decodeIfPresent(Bool.self, forKey: .on) ?? o.on; depth = try c.decodeIfPresent(Double.self, forKey: .depth)
        fish = try c.decodeIfPresent(Bool.self, forKey: .fish) ?? o.fish; gauge = try c.decodeIfPresent(Bool.self, forKey: .gauge) ?? o.gauge; still = try c.decodeIfPresent(Bool.self, forKey: .still) ?? o.still
    }
}

/// The dive that takes a day: up in the shallows in the morning, deep at night, and back up before dawn.
enum Dive {
    static let range = 3.0...45.0
    private static let points: [(hour: Double, metres: Double, light: Double)] = [(0, 45, 0.12), (4, 38, 0.12), (6.5, 6, 0.6), (9, 4, 1), (13, 11, 1), (17, 21, 0.85), (20, 34, 0.4), (22, 43, 0.15), (24, 45, 0.12)]
    static func at(hour h: Double) -> (metres: Double, light: Double) {
        let h = min(24, max(0, h)), k = points.lastIndex { $0.hour <= h }!; guard k + 1 < points.count else { return (points[k].metres, points[k].light) }
        let a = points[k], b = points[k + 1], x = (h - a.hour) / (b.hour - a.hour), t = x * x * (3 - 2 * x)
        return (a.metres + (b.metres - a.metres) * t, a.light + (b.light - a.light) * t)
    }
    static func hour(_ d: Date, _ c: Calendar = .current) -> Double { let p = c.dateComponents([.hour, .minute, .second], from: d); return Double(p.hour!) + Double(p.minute!) / 60 + Double(p.second!) / 3600 }
}

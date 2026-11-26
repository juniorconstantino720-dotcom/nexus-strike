import UIKit
import CoreGraphics

enum ProceduralTextures {
    private static let size = CGSize(width: 512, height: 512)
    private static var oliveCache: UIImage?
    private static var tanCache: UIImage?
    private static var poreCache: UIImage?

    static func sandstone() -> UIImage {
        UIGraphicsImageRenderer(size: size).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(red: 0.55, green: 0.43, blue: 0.31, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: size))
            let brickH: CGFloat = 42
            let brickW: CGFloat = 112
            for row in 0..<13 {
                let y = CGFloat(row) * brickH
                let offset: CGFloat = row.isMultiple(of: 2) ? 0 : -brickW / 2
                for col in -1..<6 {
                    let x = CGFloat(col) * brickW + offset
                    let shade = CGFloat((row * 13 + col * 7 + 80) % 17) / 100
                    c.setFillColor(UIColor(red: 0.52 + shade, green: 0.40 + shade * 0.8, blue: 0.29 + shade * 0.6, alpha: 1).cgColor)
                    c.fill(CGRect(x: x + 2, y: y + 2, width: brickW - 4, height: brickH - 4))
                    c.setStrokeColor(UIColor(red: 0.30, green: 0.25, blue: 0.20, alpha: 0.45).cgColor)
                    c.setLineWidth(2)
                    c.stroke(CGRect(x: x + 1, y: y + 1, width: brickW - 2, height: brickH - 2))
                }
            }
            drawSpeckles(c, count: 4200, color: UIColor(red: 0.19, green: 0.15, blue: 0.11, alpha: 0.12))
        }
    }

    static func plaster() -> UIImage {
        UIGraphicsImageRenderer(size: size).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(red: 0.73, green: 0.68, blue: 0.57, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: size))
            drawSpeckles(c, count: 6200, color: UIColor(red: 0.30, green: 0.25, blue: 0.19, alpha: 0.12))
            c.setStrokeColor(UIColor(red: 0.38, green: 0.31, blue: 0.24, alpha: 0.20).cgColor)
            c.setLineWidth(1)
            for i in 0..<18 {
                let x = CGFloat((i * 71) % 500)
                let y = CGFloat((i * 97) % 500)
                c.move(to: CGPoint(x: x, y: y))
                c.addLine(to: CGPoint(x: x + CGFloat((i % 4) * 3 + 4), y: y + CGFloat((i % 5) * 5 + 9)))
            }
            c.strokePath()
        }
    }

    static func sand() -> UIImage {
        UIGraphicsImageRenderer(size: size).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(red: 0.49, green: 0.39, blue: 0.28, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: size))
            drawSpeckles(c, count: 9000, color: UIColor(red: 0.17, green: 0.13, blue: 0.09, alpha: 0.15))
            for i in 0..<34 {
                let y = CGFloat((i * 43) % 512)
                c.setStrokeColor(UIColor(red: 0.72, green: 0.59, blue: 0.42, alpha: 0.11).cgColor)
                c.setLineWidth(1)
                c.move(to: CGPoint(x: 0, y: y))
                c.addLine(to: CGPoint(x: 512, y: y + CGFloat(i % 3)))
                c.strokePath()
            }
        }
    }

    static func wood() -> UIImage {
        UIGraphicsImageRenderer(size: size).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(red: 0.35, green: 0.23, blue: 0.13, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: size))
            for i in 0..<13 {
                let y = CGFloat(i) * 42
                c.setFillColor(UIColor(red: 0.43, green: 0.29, blue: 0.17, alpha: 0.8).cgColor)
                c.fill(CGRect(x: 0, y: y + 3, width: 512, height: 35))
                c.setStrokeColor(UIColor(red: 0.16, green: 0.11, blue: 0.07, alpha: 0.45).cgColor)
                c.setLineWidth(2)
                c.move(to: CGPoint(x: 0, y: y + 2))
                c.addLine(to: CGPoint(x: 512, y: y + 2))
                c.strokePath()
            }
            drawSpeckles(c, count: 1800, color: UIColor(red: 0.12, green: 0.08, blue: 0.04, alpha: 0.16))
        }
    }

    static func camoOlive() -> UIImage {
        if let oliveCache { return oliveCache }
        let image = camo(
            base: UIColor(red: 0.27, green: 0.34, blue: 0.23, alpha: 1),
            spots: [
                UIColor(red: 0.18, green: 0.24, blue: 0.16, alpha: 0.85),
                UIColor(red: 0.40, green: 0.38, blue: 0.24, alpha: 0.7),
                UIColor(red: 0.14, green: 0.18, blue: 0.12, alpha: 0.75)
            ]
        )
        oliveCache = image
        return image
    }

    static func camoTan() -> UIImage {
        if let tanCache { return tanCache }
        let image = camo(
            base: UIColor(red: 0.48, green: 0.40, blue: 0.28, alpha: 1),
            spots: [
                UIColor(red: 0.36, green: 0.30, blue: 0.20, alpha: 0.8),
                UIColor(red: 0.58, green: 0.50, blue: 0.36, alpha: 0.7),
                UIColor(red: 0.30, green: 0.34, blue: 0.22, alpha: 0.65)
            ]
        )
        tanCache = image
        return image
    }

    static func skinPores() -> UIImage {
        if let poreCache { return poreCache }
        let canvas = CGSize(width: 128, height: 128)
        let image = UIGraphicsImageRenderer(size: canvas).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(white: 0.92, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: canvas))
            drawSpeckles(c, count: 700, color: UIColor(white: 0.35, alpha: 0.08), span: 128)
            c.setFillColor(UIColor(red: 0.55, green: 0.32, blue: 0.28, alpha: 0.08).cgColor)
            c.fillEllipse(in: CGRect(x: 20, y: 30, width: 88, height: 70))
        }
        poreCache = image
        return image
    }

    static func subtleNormal() -> UIImage {
        UIGraphicsImageRenderer(size: size).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(red: 0.5, green: 0.5, blue: 1, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: size))
            for i in 0..<90 {
                let x = CGFloat((i * 67) % 500)
                let y = CGFloat((i * 113) % 500)
                c.setStrokeColor(UIColor(red: 0.53, green: 0.48, blue: 1, alpha: 0.28).cgColor)
                c.setLineWidth(2)
                c.strokeEllipse(in: CGRect(x: x, y: y, width: 9, height: 6))
            }
        }
    }

    static func roughness(level: CGFloat) -> UIImage {
        let v = max(0, min(1, level))
        return UIGraphicsImageRenderer(size: size).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(UIColor(white: v, alpha: 1).cgColor)
            c.fill(CGRect(origin: .zero, size: size))
            drawSpeckles(c, count: 2500, color: UIColor(white: 0.2, alpha: 0.08))
        }
    }

    private static func camo(base: UIColor, spots: [UIColor]) -> UIImage {
        let canvas = CGSize(width: 256, height: 256)
        return UIGraphicsImageRenderer(size: canvas).image { renderer in
            let c = renderer.cgContext
            c.setFillColor(base.cgColor)
            c.fill(CGRect(origin: .zero, size: canvas))
            for index in 0..<46 {
                let color = spots[index % spots.count]
                c.setFillColor(color.cgColor)
                let x = CGFloat((index * 53 + 17) % 230)
                let y = CGFloat((index * 89 + 11) % 230)
                let w = CGFloat(28 + (index * 7) % 40)
                let h = CGFloat(16 + (index * 5) % 28)
                c.fillEllipse(in: CGRect(x: x, y: y, width: w, height: h))
            }
            drawSpeckles(c, count: 900, color: UIColor(white: 0, alpha: 0.06), span: 256)
        }
    }

    private static func drawSpeckles(_ context: CGContext, count: Int, color: UIColor, span: Int = 512) {
        context.setFillColor(color.cgColor)
        for index in 0..<count {
            let x = CGFloat((index * 73 + index * index * 3) % span)
            let y = CGFloat((index * 137 + index * index * 5) % span)
            let diameter = CGFloat(index % 3 + 1)
            context.fillEllipse(in: CGRect(x: x, y: y, width: diameter, height: diameter))
        }
    }
}

import math


def road_tiles(layout):
    tiles = set()
    for road in layout['roads']:
        radius = road['width'] / 2
        for x, y in road['points']:
            for i in range(max(0, int(x-radius)), min(layout['width'], math.ceil(x+radius))):
                for j in range(max(0, int(y-radius)), min(layout['height'], math.ceil(y+radius))):
                    if math.hypot(i+.5-x, j+.5-y) <= radius:
                        tiles.add((i, j))
    return tiles


def terrain(layout):
    roads = road_tiles(layout)
    px, py, rx, ry = layout['plaza']
    for y in range(layout['height']):
        centre, half = layout['riverQuarterRows'][4*y+2]
        for x in range(layout['width']):
            material = 'grass'
            # Biscuit promenade widens into the tea court, with grassy coves
            # between the paths instead of a checker texture across the entire east.
            plaza = ((x-65)/21)**2 + ((y-43)/11)**2 < 1
            castle = 67 <= x <= 98 and y <= 30
            if castle:
                material = 'castle'
            elif x > centre and y < 28:
                material = 'crystal'
            if (x, y) in roads:
                material = 'checker' if 32 <= y <= 68 and x < 87 else 'road'
            if plaza or (43 <= x <= 59 and 57 <= y <= 68):
                material = 'checker'
            if abs(x+.5-centre) < half+1.5 and not any(b<=y<=d for _,b,_,d in layout['bridges']):
                material = 'grass'
            for f in layout['fields']:
                a, b, c, d = f['rect']
                if a <= x <= c and b <= y <= d:
                    material = 'butter'
            yield x, y, material

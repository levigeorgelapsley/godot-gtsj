# Where the pub's textures come from

All photographed, from [Poly Haven](https://polyhaven.com/textures), CC0. `node tools/pub-textures.mjs FOLDER` fetches them and makes `pub_colour.jpg` and `pub_shape.jpg` (which way it leans in red and green, how rough in blue).

| Set | By | Used for |
|---|---|---|
| [lacquered_cherry_wood](https://polyhaven.com/a/lacquered_cherry_wood) | Jenelle van Heerden, Rico Cilliers | table legs, trim, frames |
| [rosewood_veneer_02](https://polyhaven.com/a/rosewood_veneer_02) | Jenelle van Heerden | bar top (half the light and dark of it) |
| [wood_planks](https://polyhaven.com/a/wood_planks) | Amal Kumar | boards: bar front, tables, door |
| [dark_wooden_planks](https://polyhaven.com/a/dark_wooden_planks) | Amal Kumar | barrels |
| [red_brick](https://polyhaven.com/a/red_brick) | Rob Tuytel | walls, chimney (the edges of the mortar made steeper, by its own height map) |
| [terracotta_floor_tiles](https://polyhaven.com/a/terracotta_floor_tiles) | Dimitrios Savva | floor |
| [long_white_tiles](https://polyhaven.com/a/long_white_tiles) | Jenelle van Heerden, Sergej Majboroda | wall tiles (glazed green by tools/pub-textures.mjs) |
| [blue_metal_plate](https://polyhaven.com/a/blue_metal_plate) | Rob Tuytel | ceiling, brass, steel, iron, paint (colour taken out) |
| [fabric_leather_02](https://polyhaven.com/a/fabric_leather_02) | Rob Tuytel | seats |
| [poly_wool_herringbone](https://polyhaven.com/a/poly_wool_herringbone) | colormass, Rico Cilliers | sofas, coats, towels (colour taken out) |
| [slate_floor](https://polyhaven.com/a/slate_floor) | Dimitrios Savva | hearth, coal |
| [grey_plaster_02](https://polyhaven.com/a/grey_plaster_02) | Rob Tuytel | dirt over everything (colour taken out) |
| [metal_plate_02](https://polyhaven.com/a/metal_plate_02) | Rob Tuytel | taps: how rough they are |

Foam, stout and the bottle labels have no photograph on them; the labels are drawn in `src/RoomBar.cs`.

`pub_prints.jpg` (badges on the taps, beer mats) is drawn by `tools/pub-prints.mjs`, made-up names all, over a photograph of board: [Cardboard004](https://ambientcg.com/view?id=Cardboard004), ambientCG, CC0.

`pub_walls.jpg` (pictures, plates, clock) is put together by `tools/pub-wall-art.mjs` from four Photochrom prints of about 1890-1900, Library of Congress, no known restrictions, by way of Wikimedia Commons:

| Picture | Library of Congress number |
|---|---|
| Donegal Castle | 2002717385 |
| Temple Arch, Horn Head | 2002717387 |
| Barnesmore Gap | 2002717388 |
| Killybegs | 2002717386 |

`pub_telly.jpg` (Donegal against Derry; nobody real in it) is made in Blender by `tools/pub-telly.py`.

`pub_panes.jpg` (the street outside the windows, what's etched on them) and `pub_fire.jpg` (the flames) are made in Blender by `tools/pub-street.py` and `tools/pub-fire.py`, and put on their sheets by `tools/pub-panes.mjs` and ffmpeg. The street isn't anywhere real.

`polo_colour.png`, `polo_shape.png` and `polo_dials.png` are made in Blender by `tools/polo-sheet.py` and `tools/polo-parts.py`: no photographs, and the badge is nobody's. `car_round.png` is four pictures out of the game itself, put together by `tools/car-round.mjs`.

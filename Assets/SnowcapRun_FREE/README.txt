Snowcap Run – HD 2D Platformer Winter Tileset · FREE v1.1
by dotplays · https://dotplays.itch.io

157 sprites: 48 snow-on-rock tiles (47-blob autotile + 1 fill variant), 16 slope tiles
(45° and 22.5°, up/down, foot tiles, ceiling slopes), 16 ice-block tiles (16-mask, slippery), 9 pieces
(one-way planks, ice-sheet overlay, ice spikes), 33 props/states, 12 icons, 7 FX sheets,
16 parallax layers (day + sunset). Plus 10 endless-runner chunks. No characters (the demo uses a grey stand-in).

FOLDERS
  terrain/    snow_blob47@128/@64 (8 x 6 atlas), snow_slopes (6 x 3: row 0 up, row 1 down, row 2 ceilings),
              ice_16 (4 x 4, tile index = mask N=1 E=2 S=4 W=8)
  pieces/     single tiles + pieces_sheet@128/@64 (atlas in the order of tiles.json "pieces")
  props/      one PNG per object/state, @128 and @64. Anchor = BOTTOM CENTRE (icicles: top centre).
              Every state of a group has the same size + anchor: icicle (hang/crack/fall), flag (off/on), iceblock (intact/cracked/breaking/broken), spring (idle/boing)
              start_gate / finish_gate / distance_100/500/1000 have English text written by code; the *_blank and
              distance_post versions are empty and carry a "text_box" (px in the @128 image) for your own words.
              ramp_kicker has a walkable "surface" polyline. lantern has "light_px" for a code glow.
  icons/      12 icons (coin, gems, heart, star, snowflake, key, magnet, shield, boost, cocoa, skates), 128 + 64 px
  fx/         horizontal frame sheets + fx.json (frame size, frames, fps, anchor)
  parallax/   8 layers at 1920x1080 base (+ @half) with parallax.json (order, factor 0-1, y, auto-scroll);
              parallax/sunset/ + parallax_sunset.json = the same layers colour-graded for sunset
  chunks.json 10 endless-runner chunks, 12 rows tall. The first and last column of every chunk are solid
              from row 8 down, so any chunk can follow any other. Legend: see "LEVEL LETTERS" below.
  maps/       runner_sample.json: all chunks in a row
  tiled/      winter_snow.tsx (wang set "mixed" = 47-blob), winter_slopes.tsx (polygon collisions),
              winter_ice.tsx (wang set "edge"), winter_pieces.tsx, winter_props.tsx (objectalignment=bottom),
              runner_sample.tmx
  godot/      winter_tileset.tres (@64) and winter_tileset@128.tres: terrain set 0 "Snow on rock" (Match Corners
              and Sides), terrain set 1 "Ice" (Match Sides), slope + ceiling polygons, one-way planks, custom data
              "kind". Copy the whole SnowcapRun_FREE folder anywhere under res:// (paths are relative to the .tres).
  demo/       playable endless-runner demo, plain JavaScript + Canvas 2D. Browsers block file:// fetches, so serve
              the pack folder:  python3 -m http.server   then open http://localhost:8000/demo/
  tiles.json  one manifest: 47-blob bit order, hitboxes (fractions of a tile), slope polygons, anchors, states,
              friction of ice, FX timing, both parallax sets.

SLOPES
  Surface heights at tile edges are 0, 1/2 or 1 tile, so slopes join flat tiles and each other.
  22.5° = two tiles: "22a" (low half) + "22b" (high half). Put the matching *_foot tile under a 45° or 22a slope:
  it carries the slope's snow into the tile below. Ceiling tiles (ceil*) are the vertical mirror of the slope with
  the same name, for overhangs and cave roofs.

AUTOTILE (snow)
  bits N=1 NE=2 E=4 SE=8 S=16 SW=32 W=64 NW=128; a corner counts only when both sides next to it are solid.
  Slope and ceiling tiles count as solid neighbours in tiles.json and the demo.
  In Tiled and Godot the slope tiles are not part of the terrain set: paint the snow first,
  then place slopes and fix the tile next to them by hand.

TILED TIPS
  Paint with the Terrain brush along tile edges and corners. A single isolated block has no terrain id in Tiled:
  stamp it from the tileset. "Fill full tiles" (Ctrl) and the bucket in terrain mode grow the shape by one tile.

LEVEL LETTERS (chunks.json)
  # snow-on-rock   ~ snow + ice sheet (slippery)   / \ 45° up/down   a b 22.5° up (low, high)   c d 22.5° down (high, low)
  ( ) 45° ceilings   w x y z 22.5° ceilings   I ice block   = plank (one-way)   ^ ice spikes   C cracked ice block
  V icicle   S spring   F checkpoint flag   J ski-jump ramp (2 tiles)   Q start gate   M slalom pole   @ start
  o coin  g e gems  h heart  * star  k key  m magnet  s shield  u boost
  T t pines  L lantern  P signpost  X crate  K crystals  B bush  R boulder  G logs  N fence  D drift

SPECS
  tile 128 px master, 64 px export · light from the top-left · PNG with real transparency
  Unity: PPU 128 (or 64 for the @64 files), sprite pivot (0.5, 0) for props.

Tested in Tiled 1.12.2 and Godot 4.7.2: every file loads and exports cleanly, terrain painting gives 47/47 (snow)
and 16/16 (ice) correct tiles in both editors, with no seams. Please tell us if anything does not import cleanly.
See CHANGELOG.txt for what changed.

LITE version (glacier ice + frozen-ground materials, gentle 1:4 slopes, crumbling snow bridge, floating ice floes,
chairlift, rolling snowball, 55+ props, 36 icons, aurora night + ice cave parallax, 30 chunks, Godot runner scene)
is coming to the same itch page.

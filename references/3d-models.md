# 3D models: from Blender to Unity without fragments

For objects seen up close: cars, cabins, weapons, characters, HUD buttons. The user checks by zooming in on the screen, and most revision rounds on a driving simulator were about this ("clear lamps", "add detail", "check all the fragments"). Complete sample: `examples/blender/vehicles/` (`lib.py`, `car_ext.py`, `car_int.py`).

Contents: [Workflow](#workflow) · [Checking](#checking) · [Symptoms and causes](#symptoms-and-causes) · [Axes and sizes](#axes-and-sizes) · [Glass](#glass) · [A HUD from 3D](#a-hud-from-3d) · [Licenses](#licenses)

## Workflow

1. Everything goes through windowless Blender scripts, so results can be repeated. Fix the script, not the FBX. One Blender process at a time.
2. Open the original model, apply modifiers, remove unseen parts, merge materials, simplify, export an FBX + a materials JSON. An importer in Unity makes the materials from that JSON.
3. Rebuild the scene, capture, compare with the previous picture from the same position.
4. Keep a copy of the script before big changes.

Badly broken parts (window frames left over from a cut, torn pillars) are **rebuilt**, not patched. A patch over a jagged cut always shows from some angle.

The simulator example's car: body 117 thousand and cabin 88 thousand triangles. That runs smoothly on an emulator with a Mac GPU but has not been measured on a phone; use far fewer for traffic cars.

## Checking

**In Blender**, 10 seconds per model:
```
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --disable-autoexec \
  -P ~/.agents/skills/unity-game-maker/scripts/check_mesh.py -- Model.fbx Captures/mesh [--from x,y,z] [--hide Name]
```
Flat colour without lighting. Bright magenta = a hole in Unity (only the back side is there). It prints the number of hole pixels, islands of 1-2 faces, and open edges. `--from` looks from the inside. Open edges are not always wrong; hole pixels in a place the player sees always are. A one-pixel line at the joint of two objects is usually fine when its partner is in another file.

**In Unity**, a photo sweep (sample `examples/simulator/Editor/PhotoBooth.cs`): the car is moved to an empty place with a magenta background, then captured from the player's eyes in every direction they can look (5 directions × 3 heights), from outside all around (8 × 2), and up close at every wheel and bumper. Magenta that is not through a window = a hole.

**In the game**, from every camera, then zoom into the crop. Some flaws only appear here because lighting, MSAA and resolution differ: a dashed line on the bumper got past the sweep and was only found in the rear camera.

To separate causes, change **one** thing and capture again in the same place:

| Test | If the flaw disappears |
|---|---|
| Flat colour without lighting | the shape is intact; the cause is normals, shadows or reflections |
| No shadows | jagged shadows |
| No MSAA | glints on thin edges |
| The pixel's colour value | magenta = you see the background; pale blue = a sky reflection |

## Symptoms and causes

| Symptom | Cause | Solution |
|---|---|---|
| A pale dashed line along the bumper edge | a side a few millimetres thick from the `SOLIDIFY` modifier reflects the sky | skip `SOLIDIFY` for parts whose back is never seen |
| A false V-shaped dent in the door | normals copied (`DATA_TRANSFER`) from the original model after simplifying | remove custom normals, smooth by a 30° angle, `WEIGHTED_NORMAL` with `keep_sharp` |
| A surface with holes from one side | flipped faces; Blender shows them, Unity does not | `recalc_face_normals`, or `flip_normals` for the inside of lamps. Negative scale flips faces too |
| Black spikes near a wheel, a bar across a rim | another object (cabin floor, footwell wall) pokes through the body | narrow the inner object so it never reaches the wheel arch |
| Strips of red paint and jagged edges on window frames from inside | the outer skin is visible from the driver's eyes | cast rays from the eyes to every face; those visible from inside get a dark material. Test the corners of a face too, not only its centre |
| A rim breaks up after simplifying | stacked duplicate meshes | copy from an intact rim |
| Plate lettering with boxy shadows | the letters were given thickness | flat letters, 0.5 mm in front of the plate |
| A lamp flickers with speckles | two layers too close together | 4-10 mm apart, or move the camera's near plane further away (formula in math.md) |
| Blocky shadows up close | one shadow map texel is a few cm | shorten the shadow distance |
| Thin trim looks jagged in the game | narrower than one pixel | thicken or remove it |

Fixing one part often opens another (narrow the floor and a gap appears at the feet). So run the full sweep after **every** fix, not just a picture of the fixed part.

## Axes and sizes

- Blender is Z up and right-handed, Unity is Y up and left-handed. Exporting with `axis_forward='-Z', axis_up='Y', bake_space_transform=True`: **Blender (x, y, z) → Unity (-x, z, -y)**. A car facing -Y in Blender faces +Z in Unity, and the car's right side is at -X in Blender.
- Write this mapping at the top of the script. A wrong sign on x moves the steering wheel to the other side.
- Measure from the model, do not guess: cast rays to get the outermost skin, and keep the inside a few millimetres behind it.
- Free-form openings (windows, windscreen): take the edge loop from the glass mesh, then build the frame along that loop. Picking points one by one by coordinates easily picks the wrong ones.
- Faces from `DECIMATE` are no longer quads; do not rely on vertex order after it.
- An imported FBX may carry a 180° rotation and shifted joints when the axes are baked. When moving wheels, a steering wheel or wipers, store the child's starting rotation and multiply; do not overwrite it with a new rotation.
- Submesh order differs between models of people. Assign materials by **name**, not order. After a cut (boolean), check for empty material slots.
- Meshes without vertex colours look black in shaders that multiply by them. Fill with white on export.

## Glass

- Lamp lenses must be **clear**: a transparent material with alpha around 0.1, reflections intact, and behind it a dark lamp housing, a reflector and a projector lens. A clear lens with nothing behind it immediately shows the hole in the body.
- Window glass seen from outside may be dark; from the cabin it is hidden through camera layers so the road stays clear.

## A HUD from 3D

Buttons, wheel, pedals and levers are rendered in Blender (transparent background, the same light for all) into sprites, then laid out with uGUI. The result blends with the cabin. Sample: `examples/blender/vehicles/hud_sprites.py`, `hud_post.py`, `examples/simulator/Presentation/HudKit.cs`. Make sure the touch area is larger than the picture and buttons can be held at the same time (brake + lever).

## Licenses

- Poly Haven is CC0. BlendKit "Royalty Free" is allowed inside a commercial game, but the original files **must not be shared**: do not put them in a public repo or hand them to a client.
- A model's license does not cover trademarks and industrial design. Remove logos and names. The body of a real car that is still recognizable must be mentioned to the user before a commercial release.
- Record every asset: name, author, address, license, what it is used for.

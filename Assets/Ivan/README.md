# Alien Manure Recovery

Open `Recovery.unity` in Unity 6000.6.5f1 and press Play, or launch the local macOS player in `Build~/Recovery.app`. Choose **Start shift** for solo or host play. Up to three more players can join using the host's LAN address and the same TCP port. For two instances on one computer, use `127.0.0.1`. The default port is 47771. Each host session starts a fresh farm.

## First delivery

Face the pile and hold the left mouse button to dig. Hold the right mouse button over a loose chunk to lift it. Drop it through the processor's yellow rim. Three raw units make a fertilizer bag. Move the bag from the conveyor onto the farmer's yellow pad to earn $16. Visit the equipment counter and press E to spend team money. Tools unlock for the entire crew. Deliver three bags for a $25 contract bonus and a scanner that gives the nearest missing component’s bearing, range and depth. Installed components pay a $90 recovery grant.

| Control | Action |
| --- | --- |
| WASD, mouse | Walk and look |
| Shift, Space, left Ctrl | Sprint, jump, crouch |
| Left mouse | Use the equipped tool |
| Hold right mouse | Grab an object, the cow or another alien |
| Q / R while holding | Rotate the load |
| Left mouse while holding | Throw the held object |
| F | Aim at a farmhand and lob a visible, loose chunk within 3 m |
| 1–4 | Select shovel, vacuum, drill or gravity gun |
| E | Use counter, empty tank, select a loose tool or operate the UFO |
| Esc / F3 | Controls / diagnostics |

Three starter chunks sit by the mud trial near spawn. Tag each of the three farmhands for $10. Mud sticks to the side that was hit and stays visible to later arrivals. Chunks can still be collected and sold through the processor.

The vacuum stores raw material and pulls light bodies. The drill cuts the dark fossilized seam around the hull. The gravity gun lifts heavy loads. Grab carts to steer them and hold W or S for motor assistance on the powered model. Loose cargo can fall over the sides.

## Recovering the saucer

Most of the deposit lies under the pasture. Use E on the yellow CARGO pad east of the processor to travel between the surface and the 10 m landing. A held load travels with you. Dig out from the landing to approach the core from below.

The power cell is under the approach from spawn. Search farther left for the gravity module and beyond the hull on the right for the engine. Clear material on several sides of a discovery to free it, then bring it to the hull. Delivering the module unlocks the gravity gun repair purchase. Earth salvage goes on the farmer's pad.

Install all three components, clear 65% of the hull probe locations, and buy the extraction winch. Press E at the saucer to power it up, bring the cow aboard, then press E again to launch.

## Terrain and networking

The pile uses signed 8-bit density samples at 0.20 m spacing. Surface nets reconstruct each 16-cell chunk from a snapshot with a one-cell halo. Worker threads reuse mesh-construction buffers. The main thread installs finished meshes and budgets collider updates separately. Removed volume is the change in estimated solid occupancy across lattice samples. Material grade determines the resource yield. After each cut, a local connectivity check sweeps detached pieces of up to 32 solid samples into that cut’s yield. A wider glancing hit helps catch narrow protrusions.

The host simulates physics, casts tool rays, operates machines, and validates purchases. Peers receive interpolated body states and ordered centimetre-quantized spherical cuts. Late joiners replay cut batches. Clients compare a density checksum and request a replay on divergence. Direct TCP supports local and LAN sessions. Steam lobbies, invitations and relay transport are outside this build.

Edit `Resources/RecoveryTuning.json` for tool sizes, cooldowns, conversion rates, machine capacity, prices and terrain budgets. F3 displays frame time, mesh and collider times, dirty chunks, body count, dig rate, crew size and remaining pile volume.

## Building and verification

On macOS, run `bash Assets/Ivan/Verification~/build-macos.sh` from the project root to build the standalone player. Append `check` to build an instrumented player and run one host plus three independent clients. The check uses its own port, 49783. Use `profile` in place of `check` to run a windowed Metal host with three headless clients and print frame timing. The script creates an isolated Unity project under Ivan and removes it when finished.

The integration checks use staged funds and object positions to exercise the economy and ending. They cover shovel yield, empty-space replay, hopper and fertilizer sales, tunnel collision, vacuum collection, drill recoil, gravity grabbing and throwing, methane, component recovery, ship clearance, launch, late joins and recovery from an injected terrain mismatch. Human session length, purchase pacing, Steam behavior and four-player frame rate on a mid-range gaming PC require separate playtesting.

# Sunpress Vineyard • Festival playtest

Open `Sunpress.unity` in Unity 6000.6.5f1 or launch the macOS player in `Build~`. Click to begin. Tab skips a scene. Esc releases the cursor and saves.

## A route through the estate

1. Collect six loads of 100. Click or press E to pick and tip. Use Space inside the vat to land a super stomp. Place a bottle, hold to fill and click again to cork it.
2. Sell the first bottle at the gold pad. Buy the $12 shears. Try the denser vines uphill. Three more direct sales cover a deep basket, a vat and a six-head filler.
3. Start the packing bench using the dark switch. T adds a nearby full crate to your arms. Running with a tall stack can knock the top one off. Q sets down and F throws.
4. Send crates to the marked delivery yard. Local orders fund bigger machines. The office board lets you switch or repeat clients. G switches between local orders and the festival.
5. The hydraulic press and packing line finish a batch in the background. B briefly triples their speed. Expect slippery spills. The jack carries ten crates and the truck carries four pallets. Drive with W and S, unload with E, and exit with Q.
6. Send 1,000 bottles to the festival. A final short crate counts. Surplus sells at the normal price. Continue in free play after the estate photos.

## Local data

The macOS player uses Unity's persistent data folder, normally `~/Library/Application Support/Casa Sunpress/Sunpress Vineyard/`. The save is `festival.json`, with the previous version in `festival.json.bak`. Player position resets to the courtyard and the basket returns to hand on relaunch. Active batches, packed goods, equipment, field depletion and payments persist. Temporary effects, spills on the ground that have become puddles and ongoing physics motion reset.

Session JSON files stay on the device. Times are active game seconds. Session duration resets on each launch. Other totals follow the save. Activity times use one category per frame. Bottleneck estimates sample current stocks and the operation waiting on the player once per second. The ending compares five-minute bottle throughput with the time taken for the first bottle.

## Tuning and repeatable check

F8 opens live tuning in the Unity Editor and development builds. Changes apply to the current session. The release excludes this panel. Every bottle always consumes 600 grapes.

Run `bash Playtests~/route.sh` from WINE on macOS with Unity and Python 3 installed. The script creates an isolated project inside WINE and launches it four times. It checks a partial tap fill, a pending customer payment and two loaded pallets across relaunches. It uses real harvest, jump, purchase, press, filler and freight methods. It aims at several stations from fixed positions, chooses fruit directly, advances exhausted field blocks to ripeness when needed and models walking and input time. No money or product is granted. The normal player is untouched. The generated test folder contains the logs, screenshots and disposable test project.

The tuned route reached the first bottle at 4:31, shears at 4:39, first customer payment at 9:13, industrial line at 20:27 and completion at 30:43. It produced 1,346 bottles, including four direct sales and 342 for local customers. The test validates reachability and resource conservation. Human navigation, aiming time, overload use and preferred upgrade order can change the pace.

## Wild harvest

After the first 100 grapes, look for a sparkling coral berry. Each cascade draws from up to four nearby bunches. At capacity, the remaining fruit stays on the vine. The first king grape appears on the central path once you have bottled wine and bought shears. Click or press E to give it a downhill push. It jumps the rim near the vat if there is enough room. Jump in to burst it. The first one is worth 600 grapes, with larger crops worth up to ten bottles as the equipment improves. The king counts toward harvested fruit only once, on landing. A new customer delivery makes another one available.

Customer payments unlock three gifts. Press H to reopen the choice and 1, 2 or 3 to select. Wild vines allows any pick to start a chain of up to nine links. Lodestone extends picking reach and recovers spilled grapes after a short delay. Spring boots unlocks a second Space press in midair. Use Space at the idle hydraulic press to jump in manually.

Run `WILD_CHECK=1 bash Playtests~/route.sh` to test the optional interactions in an isolated two-launch fixture. It starts with shears, checks the field stock against the actual cascade yield, kicks the king using real physics and reloads the vat before crushing it. It then tests a double jump and magnetic recovery. The standard festival test exercises the underlying economy with optional bonuses skipped. Its timing excludes the shortcuts you may discover in live play.

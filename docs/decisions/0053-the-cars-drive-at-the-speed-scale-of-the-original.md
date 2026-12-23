# ADR-0053: The cars drive at the speed scale of the original

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: decision of the author (2026-12-23): the whole speed scale goes back to the original's, forward and in reverse, in both driving modes; design of the OpenSpec change `restore-original-speed-scale`, decisions 1 to 4, approved by the author the same day; completed after the independent review of the same day (rails, simulation brake)

## Context

- The original moves the car by `speed * carDir * moveFactor * 1.75f` (`RacingGameOriginal/Core/GameLogic/CarPhysics.cs:800`) and shows `speed * 1.609344 * 3.6` mph (`CarPhysics.cs:107-109`): 275 mph shown are 83.07 world units per second.
- RacingGameCasaEngine set 275 mph to 36 units per second in arcade mode and 38 in simulation mode (`RacingGame.Gameplay/Cars/CarPerformanceProfile.cs`), on tracks of the original size: every car was 2.2 to 2.3 times too slow, and slower still in reverse, where all cars stopped at 12 units per second.
- Its accelerations were already close to the original's in units per second squared during the first seconds. Multiplying them by the ratio of the scales would have been wrong.

## Decision

- **One scale.** Both driving modes convert speeds with one constant, 1.75 / (1.609344 x 3.6) = 0.30206 world units per second per mph. Changing the shown value instead of the speed was rejected: the meter would tell the truth and the car would stay slow.
- **Top speeds.** The nominal top speeds are the original's: 288.75, 275 and 242 mph (`RacingGameOriginal/Core/GameScreens/CarSelection.cs`).
- **Arcade mode follows the law of the original**, not enlarged coefficients: a force that builds up and fades, a resistance that grows with speed, the brake of the Down key, and the bounds of `CarPhysics.Update`, with the original mass and acceleration of each car. Coasting and reversing follow from that law and have no constant of their own. The gearbox no longer changes the force in arcade mode; it still gives the gear and the revolution counter.
- **Simulation mode keeps its tyres, its springs and its gearbox**, a creation of the port. Its coefficients are tuned to reach the straight-line targets of the original with a wider tolerance, and its grip and damping follow the scale, so that at a given shown speed the car keeps the radius it had.
- **The simulation brake has two values**, `MaxBrakeForce` at the top speed and `BrakeForceAtRest` near a stop, and follows the speed between them. The original slows by about 42 units per second squared above three quarters of its top speed and by 17 below a quarter; one constant force missed its braking times by up to 31%.
- **Guard rails follow the rule of the original in both modes** (`CarPhysics.cs:913-1106`). The angle is the one between the nose and the rail.
  - At 45 degrees or more, the car stops and its drive is cut.
  - Below, while the car moves into the rail, it keeps 0.93 of its speed per 1/60 s when the front corner touches and 0.96 when the rear one does, its drive is cut, and the rail turns it by the angle divided by 1.5 (front) or 2.5 (rear), at 1.625 rad/s at most and with the delay of the steering. That delay carries the nose 1 to 12 degrees past the rail, and the car leaves it.
  - In simulation mode the car turns together with its velocity, loses its yaw rate, and its drive builds up again in 0.4 s, the pace of the force of the original.
- **Reverse stops at 131, 149 and 159 mph**, by car, in both modes: what the law of the original gives with the Down key.
- **Steering in arcade mode** has the turn rate of the original, 1.625 rad/s at full lock with the default sensitivity, constant above 20 mph and reached progressively. The radius therefore grows with speed.

The port departs from the original on purpose where its behaviour looks accidental or is not a matter of scale:

- a parked car does not turn; the original turns at about 0.96 rad/s without moving;
- in reverse the car turns as a real car does, at 0.75 of the rate; the original keeps the forward direction, then inverts it near 117 mph;
- the S key does what the Down key does; in the original it drives the car backwards without braking, up to its top speed;
- a car that backs into a rail lines up with it. In the original the rail turns the tail further into it until the car stops, because the code does not look at the direction of travel;
- a frontal hit does not turn the car. Between 45 and 60 degrees the original turns it by a third of the angle, always to the left, toward the rail on one side of the road and away from it on the other;
- the friction of a rail fades below 3 units per second of sideways speed. In the original the car is pushed off the rail and touches it again after a few frames, which depends on the frame rate; the result is the same within 15%;
- while a rail turns the car, steering back into the rail has no effect;
- car 3 loses the faster rotation the port gave it: the original gives every car the same rate;
- the left trigger and the B button of the pad brake, then reverse, as the Down key does. In the original they brake at full strength and never reverse (`CarPhysics.cs:740-743`), and so do the Space key and the middle mouse button, which the port does not read. The controls of the port do not change; every braking target is that of the Down key.

## Consequences

- After a hit at 5, 20 or 40 degrees at 100 or 240 mph, the speed one and two seconds later is within 15% of the original in both modes, on both sides of the road.
- The engine counter uses a reverse ratio of its own, which reaches 90% of the redline at the reverse top speed.
- The driving always advances by 1/60 s in the game, which has a fixed step whatever the display rate. The bench also runs at 30 and 144 steps per second; simulation turns differ there by about 3% at 144 (measured by the independent review), which the game never uses.
- The shown speed after three seconds falls to about 91, 108 and 119 mph in arcade mode, from 288, 234 and 240: the car now takes 8 to 15 seconds and more to reach its top speed, as in the original.
- `scripts/RgceDrivingBench` measures the cars by their displacement in the world, without a window, against the figures of the original. It fails when the shown speed and the displacement differ by more than 1%.
- The two car audits of the game change; their references must be adopted again by the author.
- The best times written in the game stay. The design estimated that none could be reached in arcade mode at the former speed, and that all can be at this one.

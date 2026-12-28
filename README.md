# Five Nights at Jeb

A family restaurant for Kerbal Space Program. By day there's pizza, an arcade and a robot band. By night you're the guard, and the robots walk around. Wernher von Kerman built five of them, and they all came out looking like Jeb.

You play it from the inside, in first person.

![Bon Jeb in the left door of the security office, with the hall light on](docs/left-door.jpg)

By day:

| | |
|---|---|
| ![Jeb's Family Diner on the launch pad](docs/diner.jpg) | ![The dining area, with the band on stage](docs/dining-area.jpg) |
| ![The kitchen](docs/kitchen.jpg) | ![The party room, with a cake](docs/party-room.jpg) |
| ![Playing Mun Lander in the arcade](docs/mun-lander.jpg) | ![Spare heads backstage](docs/spare-heads.jpg) |

## How to play

1. Put **Jeb's Family Diner** (Utility tab) on the launch pad, or build it anywhere you like.
2. Walk a kerbal in through the front door, or launch with somebody aboard and press C. Y gets you out of the chair (with FreeIva).
3. Look around. Everything in the building does something when you click it.
4. When you're ready, click the time clock in the security office, on the wall behind the guard's chair, or **Clock in** on the cameras (Q). Your shift is from 12 AM to 6 AM, five nights.

The Jebs want into the office. You have two doors, two hall lights, seventeen security cameras and one battery. All of it uses Electric Charge, and when that's gone, so are you.

![The security cameras: Bon Jeb is in the west hall](docs/cameras.jpg)

- **Bon Jeb** comes to the left door, **Chica Jeb** to the right one. Check the lights.
- **Captain Crashbeard** lives in Crash Cove. If nobody watches him, he runs.
- **Jebby** only moves in the dark, and he laughs when he does.
- There is no Golden Jeb.
- You may leave the office. There's a crank in the generator room and a spare battery in the supply closet. If they see you out there, run.

| | |
|---|---|
| ![Gene Kerman calls on the first night](docs/gene.jpg) | ![Chica Jeb looks in through the right window](docs/right-window.jpg) |

The cameras see every room. These nine are without the static:

![Nine rooms at night, with a Jeb in each of them](docs/rooms.jpg)

<details>
<summary>What happens when you're too late (spoiler, and he's close)</summary>

![Captain Crashbeard's jumpscare](docs/too-late.jpg)

</details>

If it goes wrong, you get the flight log, and you can revert to launch.

| Key | |
|---|---|
| Left click or E | use, pick up, eat |
| E while carrying something | put it down or throw it |
| Q | cameras, in the office |
| A and D | next camera |
| L | flashlight |
| W A S D, Space | walking (FreeIva), and the arcade machines |
| Y | get up from a chair, or sit down (FreeIva) |

## Dependencies

- [FreeIva](https://github.com/FirstPersonKSP/FreeIva/releases) and [ModuleManager](https://github.com/sarbian/ModuleManager), both of them. **If one is missing nobody gets up**: you can play the nights from the guard's chair, but not walk around.

They aren't in the download.

## Install

You need KSP 1.12. Put the `FiveNightsAtJeb` folder into your game's `GameData`.

`Settings.cfg` has the length of a night, the difficulty, the keys, and a switch for the flickering light in jumpscares.

## Building it yourself

```bash
KSP="/path/to/Kerbal Space Program" ./build.sh
```

Needs Mono's C# compiler. The models, pictures, light and sounds are made by programs too: `Tools/make-all.sh`.

## Credits and licence

Inspired by Five Nights at Freddy's by Scott Cawthon. A fan's parody, not connected to him, Squad or Private Division. No sounds, pictures or models from either game are in here: the Jebs are dressed up from the kerbals in your own copy of KSP. The tune in the dark is by Georges Bizet.

FreeIva is by pizzaoverhead, Icecovery and JonnyOThan.

The idea is the author's. The code was written by Claude, Anthropic's AI model.

[GPL version 2](LICENSE).

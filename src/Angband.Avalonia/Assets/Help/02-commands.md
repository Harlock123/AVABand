# Moving and commands

## Moving

- **Walk** with the arrow keys, the keypad, or `h` `j` `k` `l` `y` `u` `b` `n` (AVABand's own
  keys have both — `y` `u` `b` `n` are the diagonals, handy without a keypad). Two arrow keys held
  together move diagonally too: Up and Right is north-east — and they answer "Direction?" the same
  way, for disarming, opening, closing, tunnelling or aiming at a diagonal square. Walking into a
  monster attacks it; into a closed door opens it. On a laptop, Options → *New levels never need a
  diagonal step to get anywhere* opens up the places a level would otherwise only let you reach
  diagonally, from the next new level on.
- **Run** with Shift and a direction, or `.` then a direction: you keep going until something
  interesting happens — a monster appears, the corridor branches, you reach a door or an object.
  The run is drawn a step at a time, so you can see the way you came; any other key stops it where
  it is (Options → *Draw runs a step at a time* turns that off, showing only where it ends; *Run
  pace* beside it sets how quickly the steps go by).
- **Ctrl+B** shows where you've been: your last 40 squares on this level, dotted on the map for a
  moment, and where that trail began.
- **Click** a square to travel there along the shortest known path (hold Shift to see the route
  in blue first); while looking or targeting, a yellow line shows where a shot would go, ringed where it
  would stop; **right-click** for a menu of
  what you can do there: on a monster, look, recall, attack, fire, throw or cast at it; on a door,
  trap or wall next to you, open, close, disarm or tunnel; further off, travel, walk or run there;
  on yourself, use, cast, rest, pick up, the stairs, and "Other" for the lists and screens. Click a
  line or press its letter.
- **Hold** still for a turn with `5`, `,` or the keypad's 5.

## Commands worth knowing first

- `g` pick up (on a pile, `a` takes everything there and the pile's things start at `b`), `d` drop, `w` wear or wield (each choice says whether it would suit you better than what it replaces), `t` take off; your pack and gear are always on the right.
- `q` quaff a potion, `r` read a scroll, `E` eat, `F` refuel your light — a
  lantern takes oil from a Flask of Oil or from another lantern (a torch can't be refilled). The
  General Store (1) always sells lanterns and oil.
- `f` fire your launcher's missiles (Tab fires at the nearest monster, `'` targets it), `v` throw, `a` aim a wand, `Z` or `u` use a staff, `z` zap a
  rod, `A` activate.
- `X` uses any item, whatever it is.
- `m` cast a spell, `G` learn one, `B` or `b` browse your books.
- `o` open, `c` close, `D` disarm, `T` tunnel, `R` rest, `s` steal (rogues).
- **Map pins**: right-click a square and choose *Pin a note here...* ("vault here", "come back with a
  pick"). A little red flag marks it on the map and the level map, and looking at it or hovering over it
  reads the note. Right-click it again to change or remove it. Pins are kept with the level.
- **Ctrl+E** explores: you walk on to the nearest part of the level you haven't seen, and keep going
  until something turns up — a monster in view, an object underfoot, a hurt — or there's nothing left.
- **Ctrl+Shift+E** eats your best food straight away, without a menu (the most filling food that
  won't gorge you; a scroll of Remove Hunger only if you've no food).
- **Your hireling's orders** (a sword hired at the Prancing Pony): **Ctrl+Shift+F** follow close,
  **Ctrl+Shift+H** hold here, **Ctrl+Shift+A** go for your target (choose one with `*` first). They
  take no time; Game → *Hireling* and your own right-click menu have them too, and in town that menu
  sends them home.
- `<` and `>` take the stairs you're standing on — or, anywhere else, walk you to the nearest up or
  down staircase you've found (press again there to take it; something coming into view stops the walk).
- `x` or `l` look at what is nearby (monsters, objects, traps, doors, stairs…), `*` choose a target, `[` monster list, `]` object list, `M` the level map,
  `W` scroll the map (locate), Ctrl+L centre it on you (handy with *Center map continuously* off).
- **Look around the map** without moving: hold **Ctrl** or **Alt** (on a Mac, **Option** — macOS
  keeps Ctrl+arrows for itself) and press or hold the arrows (two together go diagonally), the keypad
  or Home/End/PgUp/PgDn — or hold **Shift** and scroll (two fingers on a trackpad), drag with the
  middle mouse button, or push the gamepad's right stick (with no monster in view to aim at). The view slides over what you've seen of the
  level, lit a little brighter, with a marker in the middle and the top line naming what's there.
  Let go and it comes back to you. Nothing moves and no time passes.
- `C` character sheet, `~` knowledge (monsters, objects, runes, curses, egos, artifacts, terrain, traps, shapes, an equipment comparison, your home, your history — show only your notes, levels, uniques or artifacts, find lines by their words, and add a note — Upgrades: what you have that would suit you better, and Companions: your hireling and those who fell), `=` options, Ctrl+P message history, Ctrl+J the quest log, F11 full screen.

**The hotbar** under the map holds ten spells or items: **Alt+1** to **Alt+0**, or a click, uses
one. Click an empty slot to fill it, or drag an item from the sidebar or a spell from the spell
list onto a slot; drag a slot onto another to swap them; right-click (or Alt+Shift+digit) to change
or clear it. Items
go by kind, so the slot keeps working as you find more.

**F1** shows every command with the keys you actually have.

## Keysets

AVABand starts with its own keys. Settings → Controls has **Angband keys** (4.2's original
keyset) and **Roguelike keys** (its roguelike keyset); the option *Use the roguelike command
keyset* switches between those two. Any key can be rebound there too.

## Repeating, counts and keymaps

- **Ctrl+V** repeats your last command — the same spell, another arrow, the next potion.
- **0** then a number gives the next command a count: `0` `2` `0` `T` then a direction digs up to
  twenty times. Opening, disarming and tunnelling already try up to 99 times by themselves.
- **Keymaps** make one key type several: Settings → Controls → *New keymap…*. `ma'` casts your
  first spell at the nearest monster. With the option *Choose the book, then the spell* the menus
  ask for the book first, as Angband's do, and its keymaps (`maa'`) work as written.

## Gamepad

The D-pad or left stick moves; A confirms (or takes stairs, picks up), B cancels, X fires, Y
casts. The right trigger opens the **command wheel** (below). Hold the left trigger with a direction to run, or with A to repeat the last command. With
the left trigger held, the shoulder buttons step through the hotbar and Y uses the slot chosen; X
opens the right-click menu for the square under the look cursor (or for you), and the D-pad and A
pick from it.

**Button names and the legend:** while you play with a controller, a legend at the foot of the map
shows the buttons that matter just now and what they do: at the command prompt what A would do where
you stand (go down, pick up, enter the store, wait), and the buttons for aiming, the wheel, a menu or a
question as each comes up. It goes when you use the keyboard or mouse. Buttons are named and drawn
as on the controller in hand: Xbox (A, B, X, Y, LB, RT…), PlayStation (✕, ○, □, △, L1, R2…) or
Nintendo (whose bottom button is B; L, ZR…); Settings → Gamepad can choose one instead, or hide the
legend. Whatever the pad, confirm is the bottom face button and cancel the right one.

**Typing with the controller:** an inscription, a note or a map pin's words bring up a keyboard on
the screen when you're playing with a controller, and A on a text box in a window (a character's name,
last words, a search) does the same. Move over the keys with the D-pad or a stick and press A to type.
X rubs out, Y types a space, LT is shift (twice for capitals), RT turns to the symbols (@, !, {, = and
the rest inscriptions use), LB and RB move the caret, Start is done (an inscription is written) and B
closes it (an inscription is cancelled; a name keeps what you typed).

**The command wheel:** every command, a push of a stick and a press away. The right trigger (or
**F4** on the keyboard) opens a wheel of eight groups — Use, Combat, Magic, Gear, Explore, Travel, Info
and Game. Point at one with either stick or the D-pad and press A, and a ring of its commands opens;
point at one and press A to run it. B goes back a ring, and the trigger again puts the wheel away. Or
hold the trigger, point, and let go: what you pointed at is chosen. Commands with nothing to work on
just now (no wand to aim, no spells to cast) are dimmed. The wheel opens where you left it, on the
group and command you used last. Settings → Gamepad lays it out your way: choose a group, rename it,
and pick the command each way of its ring gives (or nothing there); *Reset wheel* puts it back.

**Rebinding and the sticks:** Settings → Controls → *Button…* binds the next button you press to an
action — or a chord: hold one button (say LB) and press another, and that button becomes a shift like
the left trigger (tapped alone it still does its own thing). Holding a button and pressing a direction
makes that button run. Settings → Gamepad sets how far a stick must lean (the dead zone: raise it if a
worn stick drifts), how soon and how fast a held direction walks on, how fast the reticle moves, and
can swap the sticks so the right one moves and the left one aims.

**Rumble:** a controller with motors shakes when you take a blow (harder the more it hurt, and
always hard when you're nearly dead), spring a trap, fall through a trap door, die, slay a unique,
land a critical hit, gain a level, teleport or dig through a wall. Only while you're playing with the
controller, never in a replay. Settings → Gamepad sets how hard (0 turns it off); *Try it* gives a buzz
to feel it by. In a drop-down there, left and
right leap ten entries at a time.

**Aiming with the right stick:** with a monster in view, flick the right stick toward one and a
reticle lands on it, with the line of fire drawn to it. Flick again to jump to the next monster that
way; hold the stick to move the reticle a square at a time. Then X fires, Y casts and LT throws at
the reticle (aiming a wand, zapping a rod or activating aims there too), A makes it your target, RB
recalls the monster under it and B puts it away. At a "Direction?" for a spell or a wand, the stick
aims the same way and A answers toward the reticle. With nothing in view to shoot at, the right
stick looks around the map instead.

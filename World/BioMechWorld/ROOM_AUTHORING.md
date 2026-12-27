# Writing a BioMechWorld room

Write the scene for a player who has been standing here for ten minutes. Then read it again as someone entering through each exit. The geography should stay the same for everyone.

## What the player reads

On normal entry, [Character.GoToRoom](../../Props/Character.cs) remembers the previous room, groups the player with the first exit that leads there if one exists, and resets their focus to the room. It sends the main description, runs the room's entry event, then sends the additional description. [Looking at the room](../../Moves/LookAt.cs) requests both descriptions again without running the entry event.

| Text | What belongs there |
| --- | --- |
| Room description | The shape of the space, one or two distinctive sensory details, and permanent landmarks. Give players enough to choose what to examine. |
| Fixed item | A short, recognizable name and a close view that rewards inspection. An ordinary fixture's full description is absent from the room overview. Introduce it briefly there if players should notice it. |
| Dynamic item | Its full description joins the main paragraph while it is a direct item of the room. Keep it short. Let this line introduce the feature, especially when darkness could conceal it. |
| Exit | Describe the threshold and what can be seen or heard through it from this side. Write the reverse exit separately from the other room. |
| Characters and loose loot | Let the room list them according to current visibility and grouping. Use `MoveToGroup` for proximity. Reserve `AddItem` on a fixture for contents. A portable object's description must still work in inventory or dropped elsewhere. |
| Events | Put actual arrivals, discoveries and changes in the relevant event. An entry event can repeat. Guard a one-time discovery with appropriate player or world state. |

[Room.GetAdditionalRoomDescription](../../Props/Room.cs) lists visible exits before characters and remaining loose items. It returns nothing in room darkness. Never rely on a line above or below to supply the subject of another description.

## Context is a removable location phrase

[Prop.GetDescription](../../Props/Prop.cs) checks the viewer's current focus. When the viewer is looking elsewhere and context is non-null, it joins the context, a comma and space, and the description with its first character lowercased. Directly targeting a prop sets focus first. Moving to a new target can also trigger that close view.

For example, the following exit could replace the wording for the descent in [BrokenBridge.cs](Temple/BrokenBridge.cs).

```csharp
new Exit(
    "Along the cavern wall",
    "A narrow strip of bridge leads to stairs cut into the rock. The steps descend into the cave.",
    undergroundCavePath,
    "BrokenBridge-To-UndergroundCavePath")
```

| View | First sentence the player reads |
| --- | --- |
| Room overview | Along the cavern wall, a narrow strip of bridge leads to stairs cut into the rock. |
| Direct look | A narrow strip of bridge leads to stairs cut into the rock. |
| Overview after arriving from the cave | Where you came from, along the cavern wall, a narrow strip of bridge leads to stairs cut into the rock. |
| Direct look after arriving from the cave | Where you came from, a narrow strip of bridge leads to stairs cut into the rock. |

The return prefix applies to every exit whose destination matches the viewer's last room. It survives direct inspection. The engine can also append closed-state text. Keep the underlying threshold description true with the door open or shut.

- Use a capitalized phrase without trailing punctuation, such as “Under the stone arch”. Use a complete sentence beginning with “A”, “An” or “The” for the body. A proper name at the start risks losing its capital.
- If the context adds nothing, use the [exit overload](../../Props/Exit.cs) without context. An empty string still produces a comma. Prefer stable, unique IDs for new persistent exits and fixtures.
- Use compass points, elevation or a permanent landmark. “At the foot of the stairs” works from either end. “Ahead”, “behind you”, “back the way you came” and “the other exit” assume a route or reading order.
- Avoid dependencies between props. “Beneath the bronze bell” works if the bell is permanent and visible. “Beside the guard” breaks when the guard moves. “Its rim is cracked” needs a subject when inspected alone.

## A fixture in three views

The [Small Ritual Chamber](Temple/SmallRitualChamber.cs) uses a dark dynamic crevice. A more precise location than “In the far back of the chamber” would be “At the base of the east wall” if that fits the map.

| View | Example |
| --- | --- |
| Lit overview | At the base of the east wall, a jagged crevice splits the rock. Its lower edge is polished smooth. |
| Lit inspection | A jagged crevice splits the rock. Its lower edge is polished smooth. |
| Dark overview | At the base of the east wall, there is darkness. |
| Dark inspection | There is darkness. |
| Dark action labels | Look into the darkness, at the base of the east wall. / Move into the darkness, at the base of the east wall. |

Dark dynamic targets require context for the look and [move](../../Moves/MoveTo.cs) labels. Keep the location identifiable without revealing the concealed feature. The dynamic item loop checks `DynamicDescription` alone, so marking a dynamic item hidden does not reliably conceal its text. An exit already appears in the exit list without that flag.

## Review before adding a room

1. Sketch the connections. Check both sides of each passage for direction, elevation and destination. Check which factory already adds the reverse exit.
2. Read the overview from each approach and with no previous room. Then look again after crossing the room. Remove any repeated arrival or assumed reaction.
3. Read each item and exit body in isolation. Then prepend context and, for exits, the return prefix. Check punctuation and repeated location phrases.
4. Take the loot, move or kill the creature, open the door and change the light. Check that the fixed prose still holds and that the player can distinguish dark targets.
5. Check the names in commands and group listings. A player should be able to connect the noun in the room to the target in the menu.

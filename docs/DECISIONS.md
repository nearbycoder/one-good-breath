# Decisions

Made without asking, as the brief wants. Newest last.

1. **One breath is one piece.** The brief says hold, turn, let go. We made the whole loop exactly one hold, so the first second of play is the whole game, and "let go at the right moment" is a sound (the glass sings) before it is a number.
2. **A burst is a product.** Going too far makes angel-hair confetti, worth about 60%, with its own styles and customers. There is no failure state anywhere.
3. **Turning is a rub, not a rotation minigame.** Any sideways movement spins the pipe and spin has inertia. The pipe also turns slowly by itself, so one finger that only holds still can finish the game.
4. **Pieces are data.** 28 rings and a few numbers redraw any piece exactly, so glass from minute one still hangs in the window at the end, and apprentices can copy *your* shapes.
5. **Build = Shape × Skin × Colour.** Three dials that change how the glass behaves instead of a tree of percentages. The upgrade screen is the workshop's real tool wall.
6. **One world shader, one glass shader.** Layers are picked per vertex so a whole street is a handful of draw calls. All lamps are our own array in the shader, which is what lets every hung piece throw coloured light on WebGL 2.
7. **Models are code.** Every model is a `.blood` file built with bloodshot, baked for ambient occlusion and thickness by our own small tool, and stored as compact meshes.
8. **No fallback to paid or generated art or sound.** Music and effects are synthesised by a program in `audio/`.

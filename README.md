# Math Vault

Math Vault is a short VR game that turns addition practice into a vault puzzle. We wanted each answer to feel like it was doing something in the room. The player enters sums on a keypad, lights up the vault one piece at a time, and opens the door to a treasure chest after four rounds.

## Run the project

1. Open the project in Unity Hub with **Unity 6.3 LTS (6000.3.22f1)**.
2. Open `Assets/MathVault/Math Vault.unity` and press **Play**.
3. For VR, use a compatible OpenXR headset or activate the Meta XR Simulator before entering Play Mode. In VR, move with the left thumbstick and interact with the keypad using a controller or tracked hand.
4. To play on a desktop, start Play Mode with the XR runtime inactive. Enter the answer with the number keys and press **Enter**. **Backspace** removes a digit. You can also click the keypad. Once the vault opens, press **Space** to enter the treasure room.

## How to play

Read the addition problem on the vault door, enter the sum, and press the green check button. Each correct answer lights one of the five lamps above the door. A wrong answer clears the entry so you can try the same problem again. After five correct answers, one section of the door turns green and the next round begins. Complete all four rounds to open the vault.

## Gameplay screenshots

**The locked vault.** The vault door shows the first problem and the keypad sits in front of it.

![A locked vault and the keypad in Unity Play Mode](docs/screenshots/01-locked-vault.png)

**Round progress.** A green door section marks a finished round. The lamps above the door show progress in the current round.

![A green door section and two lit progress lamps](docs/screenshots/02-round-progress.png)

**The vault opens.** After 20 correct answers, the door swings aside.

![The open vault door and the lit room beyond it](docs/screenshots/03-open-vault.png)

**The reward.** The player can enter the room to see the chest of gold bars and coins.

![An open treasure chest holding gold bars and coins](docs/screenshots/04-treasure-room.png)

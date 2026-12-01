
![Logo](https://img.itch.zone/aW1nLzI3MzM3MTE4LnBuZw==/original/eYw0cd.png)





# VideoGameCapture (VGC) - The Flexible Alternative

VideoGameCapture (VGC) is a powerful alternative to the Elgato Game Capture Software, designed to work seamlessly with almost any capture card.

With VGC, you can display the video feed from your capture card directly on your monitor with minimal to no delay, ensuring a smooth and responsive gaming experience. Play your favorite games directly from your capture card!

Want to share your gameplay? Stream the VGC software on Discord to showcase your skills live to friends, or integrate it as a game capture source in OBS to enhance your streams effortlessly.

*This is my first project using Unity and C#. I like programming but I'm not an expert if you see stuff that can be improved please let me know!*

[Download](https://immernochnoah.itch.io/videogamecapture)

## Installation 🛠

- Download the latest Version of VGC from [Itch.io](https://immernochnoah.itch.io/videogamecapture)
- Open the .rar file and click on the VideoGameCapture.exe
- Select your Capture Card
- Select you Capture Card Microfone Source
- Have fun

### Linux (.deb) 🐧

You can turn the Linux build into an installable `.deb` package. Once it's installed, VGC shows up in your app menu with its icon. See [packaging/linux](packaging/linux/README.md).

## Troubleshooting 🚧
If you experience any audio issues with the new engine, please check your settings.json.
Try changing the "audioDelay": 0.01 value to 0.02 or slightly higher until the problem is resolved. 

Important: Do not set this value higher than 0.30!
    
## Requirements 📑

- Capture card should support 1920p+.
- Capture card support 60fps / 30fps.

## Libraries and Resources Used 📚

- [LeanTween](https://assetstore.unity.com/packages/tools/animation/leantween-3595)
- [Unity-UI-Rounded-Corners](https://github.com/kirevdokimov/Unity-UI-Rounded-Corners)
- [FMOD](https://www.fmod.com/)
## Screenshots V0.0.14
*Main Menu without a Capture Card*
![without a Capture Card](https://img.itch.zone/aW1hZ2UvMjAxNzczNi8yNzMwNzU2OC5wbmc=/original/JDrpDU.png)
## Screenshots V0.0.8
*Main Menu with a Nintendo Switch*
![Nintendo Switch](https://img.itch.zone/aW1hZ2UvMjAxNzczNi8xOTI1NDQyMy5wbmc=/original/OY1T%2BT.png)
*This is how you use the software*
![VideoGameCapture tutorial](https://i.imgur.com/xpNwiPG.png)

Licensed under GPLv3. If you use this code, you must keep it open and give credit.

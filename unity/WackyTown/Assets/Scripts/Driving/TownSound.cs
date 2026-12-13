namespace WackyTown.Driving
{
    // The sounds of the joyride, named as main.js's sfx calls name them (audio.js). The game says what happened and how hard; the
    // view plays it. The checks give no sound (ITownView.Sounds is null there), so the game's calls to it are skipped.
    public interface ITownSound
    {
        void Hit(string type, double amount);        // sfx.hit: a knock, in the voice of the car's kind
        void Land(string type, double amount);       // sfx.land: a landing
        void Rip(double amount);                     // sfx.rip: a seam splits
        void Smash(bool big);                        // sfx.smash: a prop is knocked over (big: a heavy one)
        void Wreck(double amount);                   // sfx.wreck: a car bursts apart
        void Ability(string kind, double amount);    // sfx.ability: a special goes off ('jump', 'nitro', 'grip' or 'shock')
        void Splash();                               // sfx.splash: a car goes into the river
        void Thump(double amount);                   // sfx.thump: a townsperson is hit, or lands with a flop
        void Eek(double voice);                      // sfx.eek: a townsperson dives out of a car's way
        void Squeak(double voice);                   // sfx.squeak: a townsperson is bonked
        void Honk(double distance, int kind);        // sfx.honk: a car in a jam honks
        void Coin();                                 // sfx.coin: a golden button is found
        void Beep(bool go);                          // sfx.beep: a countdown's beep, or the GO (go)
        void Chime();                                // sfx.chime: a checkpoint is passed
        void Fail();                                 // sfx.fail: the clock runs out
        void Fanfare(bool won);                      // sfx.fanfare: a race is over (won: the fanfare, else the other one)
        void Fall();                                 // sfx.fall: a car goes off the track in the stunt race
        void Horn(string type);                      // sfx.horn: the horn, in the voice of the car's kind
        void Showcase(string type);                  // sfx.showcase: a car is shown in the garage
        void Click();                                // sfx.click: a menu button is pressed
    }
}

namespace WackyTown.Tracks
{
    // The colours of one stunt park, from PALETTES in stuntpark.js: the sides, the cushion rails and their stripes, the knitted
    // piping, and the thread colours the cotton reels are picked from. The colours are sRGB hex, as the game writes them.
    public sealed class StuntPalette
    {
        public string Side, Rail, Rail2, Pipe;
        public string Road="#5e5b66";
        public string[] Thread;

        // PALETTES[trackId], or loom's when the id has none (stuntpark.js: PALETTES[id] || PALETTES.loom).
        public static StuntPalette For(string trackId)
        {
            switch (trackId)
            {
                case RibbonRush.Id:
                    var gift=Make("#8d1945","#16836b","#fff2dd","#ffcc61",new[]{"#b71b44","#147961","#f0b849"});
                    gift.Road="#bb2349";
                    return gift;
                case "bobbin": return Make("#8a63d2", "#2a9d8f", "#fff6e0", "#f7a1c4", new[] { "#f7a1c4", "#8a63d2", "#90be6d", "#f2c14e", "#7fc8f0" });
                case "thimble": return Make("#e8772e", "#3d7fd9", "#fff6e0", "#90be6d", new[] { "#3d7fd9", "#e8772e", "#f2c14e", "#e84a5f", "#90be6d" });
                case "button": return Make("#2a9d8f", "#f2a541", "#fff6e0", "#e84a5f", new[] { "#f2a541", "#2a9d8f", "#e84a5f", "#8a63d2", "#7fc8f0" });
                case "pincushion": return Make("#d6343f", "#2a9d8f", "#fff6e0", "#f2c14e", new[] { "#d6343f", "#f2c14e", "#2a9d8f", "#7fc8f0", "#c3aed6" });
                case "zipper": return Make("#f2c14e", "#2a2d43", "#fff6e0", "#e84a5f", new[] { "#2a2d43", "#f2c14e", "#e84a5f", "#7fc8f0", "#90be6d" });
                case "slalom": return Make("#c3aed6", "#e84a5f", "#fff6e0", "#2a9d8f", new[] { "#e84a5f", "#c3aed6", "#7fc8f0", "#f2c14e", "#2a9d8f" });
                case "rolling": return Make("#90be6d", "#f7a1c4", "#fff6e0", "#8a63d2", new[] { "#90be6d", "#f7a1c4", "#f2c14e", "#3d7fd9", "#ff8a3d" });
                case "yoyo": return Make("#ff8a3d", "#2a9d8f", "#fff6e0", "#f2c14e", new[] { "#ff8a3d", "#2a9d8f", "#e84a5f", "#7fc8f0", "#c3aed6" });
                case "thread": return Make("#7fc8f0", "#f2c14e", "#2a2d43", "#f7a1c4", new[] { "#f2c14e", "#7fc8f0", "#e84a5f", "#90be6d", "#8a63d2" });
                case "gate": return Make("#9be7a6", "#1d3b2f", "#fff6e0", "#e84a5f", new[] { "#1d3b2f", "#9be7a6", "#f2c14e", "#e84a5f", "#7fc8f0" });
                case "double": return Make("#ffb4a2", "#5c2a4a", "#fff6e0", "#2a9d8f", new[] { "#5c2a4a", "#ffb4a2", "#f2c14e", "#7fc8f0", "#90be6d" });
                case "crest": return Make("#a5d8ff", "#274c77", "#fff6e0", "#f2c14e", new[] { "#274c77", "#a5d8ff", "#e84a5f", "#f7a1c4", "#2a9d8f" });
                case "twin": return Make("#ffd6a5", "#6d2e46", "#fff6e0", "#3d7fd9", new[] { "#6d2e46", "#ffd6a5", "#3d7fd9", "#90be6d", "#c3aed6" });
                case "summit": return Make("#cdb4db", "#2b2d42", "#fff6e0", "#f2a541", new[] { "#2b2d42", "#cdb4db", "#f2a541", "#e84a5f", "#7fc8f0" });
                case "triple": return Make("#ffadad", "#3d2c8d", "#fff6e0", "#f2c14e", new[] { "#3d2c8d", "#ffadad", "#f2c14e", "#7fc8f0", "#90be6d" });
                case "gatekeep": return Make("#bde0fe", "#0b3954", "#fff6e0", "#e84a5f", new[] { "#0b3954", "#bde0fe", "#e84a5f", "#f2c14e", "#2a9d8f" });
                case "climbdrop": return Make("#ffd166", "#06d6a0", "#fff6e0", "#8a63d2", new[] { "#06d6a0", "#ffd166", "#8a63d2", "#e84a5f", "#7fc8f0" });
                case "loopline": return Make("#caffbf", "#9d4edd", "#fff6e0", "#f2a541", new[] { "#9d4edd", "#caffbf", "#f2a541", "#3d7fd9", "#e84a5f" });
                case "finale": return Make("#fdffb6", "#e63946", "#2b2d42", "#3d7fd9", new[] { "#e63946", "#fdffb6", "#3d7fd9", "#2a9d8f", "#f2c14e" });
                default: return Loom();
            }
        }

        static StuntPalette Loom()
        {
            return Make("#3d7fd9", "#e84a5f", "#fff6e0", "#f2c14e", new[] { "#e84a5f", "#2a9d8f", "#f2c14e", "#7fc8f0", "#c3aed6" });
        }

        static StuntPalette Make(string side, string rail, string rail2, string pipe, string[] thread)
        {
            return new StuntPalette { Side = side, Rail = rail, Rail2 = rail2, Pipe = pipe, Thread = thread };
        }
    }
}

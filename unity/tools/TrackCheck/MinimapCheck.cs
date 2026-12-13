using System;
using System.IO;
using WackyTown.Town;

// --minimap prints the minimap's base picture (Town/Minimap.cs) and the frames it draws for four cars and mark sets, one line for each
// canvas paint. It is for diff against tools/town/dump_minimap_js.mjs, which prints the same paints from minimap.js through a recording
// canvas. It needs no data files, so Program.cs handles it before they are read.
public static class MinimapCheck
{
    // A car's place and heading, the game's time, and the marks on the map that frame.
    sealed class Scene
    {
        public double X, Z, Heading, T;
        public MinimapMark[] Marks;
    }

    static MinimapMark M(double x, double z, string kind, string colour = null)
    {
        return new MinimapMark { X = x, Z = z, Kind = kind, Colour = colour };
    }

    public static int Run(TextWriter output)
    {
        var layout = new TownLayout();
        var builder = new TownBuilder(layout, 7);
        builder.Build();
        var map = new Minimap(layout, builder.Landmarks);

        output.WriteLine("base");
        foreach (BaseShape s in map.Base) output.WriteLine(s.Text());

        var scenes = new[]
        {
            new Scene
            {
                X = -30, Z = 3, Heading = Math.PI / 2, T = 1.0,
                Marks = new[] { M(-20, 5, "button"), M(-30, 3, "button"), M(300, 300, "button"), M(10, -40, "cop"), M(-100, 80, "cop"), M(0, 0, "nothing") },
            },
            new Scene
            {
                X = 120, Z = -45, Heading = 2.7, T = 1.3,
                Marks = new[] { M(125, -50, "cp"), M(140, -60, "cp2"), M(110, -40, "rival", "#3d7fd9"), M(400, 0, "rival"), M(100, -20, "cop"), M(119, -44, "button"), M(-90, -200, "cp") },
            },
            new Scene { X = 0, Z = 0, Heading = -1.2, T = 0.2, Marks = new MinimapMark[0] },
            new Scene
            {
                X = -200, Z = -200, Heading = 0, T = 5.5,
                Marks = new[] { M(-190, -190, "cop"), M(-200, -150, "cp2"), M(-260, -280, "button"), M(-200, -200, "rival", "#f2c14e") },
            },
        };

        for (int i = 0; i < scenes.Length; i++)
        {
            Scene s = scenes[i];
            output.WriteLine("frame " + i);
            MinimapFrame f = map.Frame(s.X, s.Z, s.Heading, s.Marks, s.T, 150);
            foreach (string line in f.Lines()) output.WriteLine(line);
        }
        return 0;
    }
}

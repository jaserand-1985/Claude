using System;
using System.Globalization;
using System.IO;
using WackyTown.Town;

// --town-ao <out.raw> bakes the town's contact-shadow map (TownAoMap.cs) after the whole build, as town.js's makeAOMap does, and
// writes it as Size x Size bytes, row 0 first. tools/town/dump_ao_js.mjs writes the same map from the three.js game in headless
// Chromium, and tools/town/compare_ao.mjs sets the two against each other. It needs no data files.
public static class TownAoCheck
{
    public static int Run(string path, TextWriter output)
    {
        var town = new TownBuilder(new TownLayout(), 7);
        town.Build();
        byte[] map = TownAoMap.Build(town.Ao);
        File.WriteAllBytes(path, map);
        long sum = 0;
        int min = 255, max = 0;
        foreach (byte b in map)
        {
            sum += b;
            if (b < min) min = b;
            if (b > max) max = b;
        }
        output.WriteLine("ao size " + TownAoMap.Size + " footprints " + town.Ao.Count + " min " + min + " max " + max
            + " mean " + ((double)sum / map.Length).ToString("F3", CultureInfo.InvariantCulture));
        return 0;
    }
}

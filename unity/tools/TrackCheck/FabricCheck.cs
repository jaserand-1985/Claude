using System;
using System.IO;
using System.Security.Cryptography;
using WackyTown.Plush;

// Makes the fabric texture array (FabricTexture.cs) and writes a SHA-256 of each of its layers, to compare with the three.js
// build (tools/fabric/dump_fabric_js.mjs). The two outputs should be identical.
public static class FabricCheck
{
    public static int Run(TextWriter o)
    {
        const int S = 256;
        byte[] data = FabricTexture.Generate(S);
        int per = S * S * 4;
        for (int k = 0; k < FabricTexture.Layers; k++)
        {
            byte[] hash = SHA256.HashData(new ReadOnlySpan<byte>(data, k * per, per));
            o.WriteLine("layer " + k + " " + Convert.ToHexString(hash).ToLowerInvariant());
        }
        return 0;
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Plush;

namespace WackyTown.Game
{
    // Turns the plush geometry from Scripts/Plush into Unity meshes. Each vertex's panel data goes in the UV channels, and the
    // plush material is the fabric shader (Assets/Shaders/PlushFabric.shader), which reads them.
    public static class PlushCar
    {
        public const string FabricShaderName = "WackyTown/Plush Fabric";
        public const string VertexColourShaderName = "WackyTown/Plush Vertex Colour";

        // The mesh as Unity draws it. The positions, normals and colours are in the frame PlushMesh.InUnityFrame gives. The
        // panel data are in the UV channels: UV0 the panel coordinates (m), UV1 the panel's size (m), UV2 the fabric, the
        // pattern, the scale times 16 and the seam, and UV3 the pattern's four parameters.
        public static Mesh ToMesh(PlushMesh m, string name)
        {
            var mesh = new Mesh { name = name };
            if (m.VertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;

            int count = m.VertexCount;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var colours = new Color[count];
            var panelST = new Vector2[count];
            var panelSize = new Vector2[count];
            var fabric = new Vector4[count];
            var pattern = new Vector4[count];
            for (int v = 0; v < count; v++)
            {
                vertices[v] = new Vector3((float)m.Pos[v * 3], (float)m.Pos[v * 3 + 1], (float)m.Pos[v * 3 + 2]);
                normals[v] = new Vector3((float)m.Nrm[v * 3], (float)m.Nrm[v * 3 + 1], (float)m.Nrm[v * 3 + 2]);
                colours[v] = new Color((float)m.Col[v * 3], (float)m.Col[v * 3 + 1], (float)m.Col[v * 3 + 2], 1f);
                panelST[v] = new Vector2((float)m.St[v * 2], (float)m.St[v * 2 + 1]);
                panelSize[v] = new Vector2((float)m.Pan[v * 2], (float)m.Pan[v * 2 + 1]);
                fabric[v] = new Vector4((float)m.Fab[v * 4], (float)m.Fab[v * 4 + 1], (float)m.Fab[v * 4 + 2], (float)m.Fab[v * 4 + 3]);
                pattern[v] = new Vector4((float)m.Pat[v * 4], (float)m.Pat[v * 4 + 1], (float)m.Pat[v * 4 + 2], (float)m.Pat[v * 4 + 3]);
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colours;
            mesh.SetUVs(0, panelST);
            mesh.SetUVs(1, panelSize);
            mesh.SetUVs(2, fabric);
            mesh.SetUVs(3, pattern);
            mesh.triangles = m.Idx;
            mesh.RecalculateBounds();
            return mesh;
        }

        // The plush material for the cars, the reel pillars and the cushion: the fabric shader, with the fabric layers bound.
        // Without the shader it falls back to the vertex-colour material.
        public static Material CreateMaterial()
        {
            Shader shader = Shader.Find(FabricShaderName);
            if (shader == null)
            {
                Debug.LogError("PlushCar: the shader " + FabricShaderName + " is missing from the project. Using the vertex-colour shader.");
                return CreateVertexColourMaterial();
            }
            FabricTextures.EnsureBound();
            return new Material(shader);
        }

        // A material that lights the mesh and shows its vertex colours, with no fabric. The road uses it until RoadMesh has the
        // panel data (Assets/Shaders/PlushVertexColour.shader).
        public static Material CreateVertexColourMaterial()
        {
            Shader shader = Shader.Find(VertexColourShaderName);
            if (shader == null)
            {
                Debug.LogError("PlushCar: the shader " + VertexColourShaderName + " is missing from the project.");
                return null;
            }
            return new Material(shader);
        }
    }
}

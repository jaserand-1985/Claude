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

        // The mesh as Unity draws it. The positions, normals and colours are in the frame PlushMesh.InUnityFrame gives, and the
        // panel data are set by SetPanelData. The per-vertex tint (fabric.js's aTint) goes in UV4, where only the tinted instanced
        // material reads it.
        public static Mesh ToMesh(PlushMesh m, string name)
        {
            var mesh = new Mesh { name = name };
            if (m.VertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;

            int count = m.VertexCount;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var colours = new Color[count];
            for (int v = 0; v < count; v++)
            {
                vertices[v] = new Vector3((float)m.Pos[v * 3], (float)m.Pos[v * 3 + 1], (float)m.Pos[v * 3 + 2]);
                normals[v] = new Vector3((float)m.Nrm[v * 3], (float)m.Nrm[v * 3 + 1], (float)m.Nrm[v * 3 + 2]);
                colours[v] = new Color((float)m.Col[v * 3], (float)m.Col[v * 3 + 1], (float)m.Col[v * 3 + 2], 1f);
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colours;
            SetPanelData(mesh, m.St, m.Pan, m.Fab, m.Pat);
            if (m.Tint != null && m.Tint.Length == count)
            {
                var tints = new Vector4[count];
                for (int v = 0; v < count; v++) tints[v] = new Vector4((float)m.Tint[v], 0f, 0f, 0f);
                mesh.SetUVs(4, tints);
            }
            mesh.triangles = m.Idx;
            mesh.RecalculateBounds();
            return mesh;
        }

        // Sets the panel data of a mesh's vertices in its UV channels, which the fabric shader reads: UV0 the panel coordinates
        // (st), UV1 the panel's size, UV2 the fabric, pattern, scale times 16 and seam, and UV3 the pattern's four parameters.
        // Each array holds its values vertex by vertex: two each for st and the size, four each for the others. The mesh's
        // vertices must be set first.
        public static void SetPanelData(Mesh mesh, double[] st, double[] size, double[] fab, double[] pat)
        {
            int count = mesh.vertexCount;
            var panelST = new Vector2[count];
            var panelSize = new Vector2[count];
            var fabric = new Vector4[count];
            var pattern = new Vector4[count];
            for (int v = 0; v < count; v++)
            {
                panelST[v] = new Vector2((float)st[v * 2], (float)st[v * 2 + 1]);
                panelSize[v] = new Vector2((float)size[v * 2], (float)size[v * 2 + 1]);
                fabric[v] = new Vector4((float)fab[v * 4], (float)fab[v * 4 + 1], (float)fab[v * 4 + 2], (float)fab[v * 4 + 3]);
                pattern[v] = new Vector4((float)pat[v * 4], (float)pat[v * 4 + 1], (float)pat[v * 4 + 2], (float)pat[v * 4 + 3]);
            }
            mesh.SetUVs(0, panelST);
            mesh.SetUVs(1, panelSize);
            mesh.SetUVs(2, fabric);
            mesh.SetUVs(3, pattern);
        }

        // The plush material for the cars, the reel pillars, the cushion and the road: the fabric shader, with the fabric layers
        // bound. Without the shader it falls back to the vertex-colour material.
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

        // The pointer's material (modes.js arrowMat): the plush, transparent at this opacity, with no depth write and no depth test, so that it is
        // blended over the scene and drawn over everything. It goes in Unity's transparent queue, two places on, as modes.js's renderOrder of 2
        // puts it after the other transparent objects. The properties are the shader's (PlushFabric.shader's Properties).
        public static Material CreateSeeThroughMaterial(float opacity)
        {
            Material m = CreateMaterial();
            if (m == null) return null;
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_ZTest", (float)CompareFunction.Always);
            m.SetFloat("_Opacity", opacity);
            m.renderQueue = 3000 + 2;
            return m;
        }

        // A material that lights the mesh and shows its vertex colours, with no fabric (Assets/Shaders/PlushVertexColour.shader).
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

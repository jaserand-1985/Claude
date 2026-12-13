using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Plush;

namespace WackyTown.Game
{
    // Turns the plush geometry from Scripts/Plush into Unity meshes, and gives them a material that shows the vertex colours.
    public static class PlushCar
    {
        public const string ShaderName = "WackyTown/Plush Vertex Colour";

        // The mesh as Unity draws it. The positions, normals and colours are in the frame PlushMesh.InUnityFrame gives.
        public static Mesh ToMesh(PlushMesh m, string name)
        {
            var mesh = new Mesh { name = name };
            if (m.VertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;

            var vertices = new Vector3[m.VertexCount];
            var normals = new Vector3[m.VertexCount];
            var colours = new Color[m.VertexCount];
            for (int v = 0; v < m.VertexCount; v++)
            {
                vertices[v] = new Vector3((float)m.Pos[v * 3], (float)m.Pos[v * 3 + 1], (float)m.Pos[v * 3 + 2]);
                normals[v] = new Vector3((float)m.Nrm[v * 3], (float)m.Nrm[v * 3 + 1], (float)m.Nrm[v * 3 + 2]);
                colours[v] = new Color((float)m.Col[v * 3], (float)m.Col[v * 3 + 1], (float)m.Col[v * 3 + 2], 1f);
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colours;
            mesh.triangles = m.Idx;
            mesh.RecalculateBounds();
            return mesh;
        }

        // A material that lights the mesh and shows its vertex colours (Assets/Shaders/PlushVertexColour.shader).
        public static Material CreateMaterial()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("PlushCar: the shader " + ShaderName + " is missing from the project.");
                return null;
            }
            return new Material(shader);
        }
    }
}

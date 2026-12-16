using UnityEngine;

namespace WackyTown.Game
{
    internal sealed partial class ValleyArt
    {
        static Mesh BeaconCone()
        {
            // Open frustum. Distance rings preserve the depth fade at grazing angles.
            const int slices=40, rings=12;
            var v=new Vector3[slices*(rings+1)];
            int[] tris=new int[rings*slices*6];
            int k=0;
            for(int j=0;j<=rings;j++)
            {
                float z=3.1f+222*j*j/(float)(rings*rings);
                float radius=1.44f+z*.106f;
                for(int i=0;i<slices;i++)
                {
                    float a=2*Mathf.PI*i/slices;
                    int p=j*slices+i;
                    v[p]=new Vector3(radius*Mathf.Cos(a),radius*Mathf.Sin(a),z);
                    if(j==0) continue;
                    int q=j*slices+(i+1)%slices;
                    tris[k++]=p; tris[k++]=q; tris[k++]=p-slices;
                    tris[k++]=q; tris[k++]=q-slices; tris[k++]=p-slices;
                }
            }
            var mesh=new Mesh{name="Rotating lighthouse beam",vertices=v,triangles=tris};
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

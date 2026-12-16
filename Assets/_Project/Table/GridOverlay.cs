using System.Collections.Generic;
using Tavolo.Core.Maps;
using UnityEngine;

namespace Tavolo.Table
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GridOverlay : MonoBehaviour
    {
        public void Build(GridSpec g)
        {
            var verts = new List<Vector3>();
            var idx = new List<int>();
            for (var c = 0; c <= g.Cols; c++) Line(verts, idx, new Vector3(c, 0), new Vector3(c, -g.Rows));
            for (var r = 0; r <= g.Rows; r++) Line(verts, idx, new Vector3(0, -r), new Vector3(g.Cols, -r));
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetIndices(idx, MeshTopology.Lines, 0);
            GetComponent<MeshFilter>().sharedMesh = mesh;

            var mat = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 1f, 1f, 0.25f) };
            var mr = GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = -5;
        }

        static void Line(List<Vector3> v, List<int> i, Vector3 a, Vector3 b)
        {
            i.Add(v.Count); i.Add(v.Count + 1);
            v.Add(a); v.Add(b);
        }
    }
}

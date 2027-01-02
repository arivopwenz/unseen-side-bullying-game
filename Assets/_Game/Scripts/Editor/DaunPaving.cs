using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BullyingGame.EditorTools
{
    // Each patch has its own small step query and dynamic buffer. No per-leaf objects or colliders.
    internal sealed class DaunPaving
    {
        internal const string Path = "Assets/_Game/Art/Props/SchoolSalvage/FallenLeaves";
        readonly Mesh template = AssetDatabase.LoadAssetAtPath<Mesh>(Path + ".asset");
        readonly System.Random rng = new(8831);
        readonly List<Vector3> positions = new();
        readonly List<Vector2> uv = new();
        readonly List<int> triangles = new();
        readonly Vector3[] source;
        readonly Vector2[] tex;
        readonly int[] indices;
        const int Stride = BullyingGame.Interaction.FootstepLeaves.Stride;

        internal DaunPaving()
        {
            source = template.vertices;
            tex = template.uv;
            indices = template.triangles;
            if (source.Length % Stride != 0 || indices.Length < 54)
                throw new InvalidOperationException("Periksa susunan mesh FallenLeaves.");
        }

        float Rand(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

        internal Mesh Patch(string id, Vector3 center, (float x, float z, float dx, float dz, int count)[] drifts)
        {
            positions.Clear();
            uv.Clear();
            triangles.Clear();
            foreach (var (x, z, dx, dz, count) in drifts)
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = Rand(0, Mathf.PI * 2);
                    float distance = Rand(.06f, 1);
                    var p = new Vector3(x + dx * distance * Mathf.Sin(angle), Rand(.006f, .013f),
                        z + dz * distance * Mathf.Cos(angle)) - center;
                    int start = rng.Next(source.Length / Stride) * Stride;
                    Vector3 pivot = source[start + 7];
                    pivot.y = 0;
                    Quaternion turn = Quaternion.Euler(0, Rand(0, 360), 0);
                    float size = Rand(.79f, 1.35f);
                    int first = positions.Count;
                    for (int k = 0; k < Stride; k++)
                    {
                        positions.Add(p + turn * (source[start + k] - pivot) * size);
                        uv.Add(tex[start + k]);
                    }
                    for (int k = 0; k < 54; k++) triangles.Add(first + indices[k]);
                }
            }
            var mesh = new Mesh { name = id };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}

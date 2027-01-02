#region

using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

#endregion

namespace NebulaWorld.Planet;

// CPU version of the game's compute shader "PlanetATFieldGenerate", for a server without a graphics card.
// It gives every vertex of the shield mesh its height and normal, and adds up how much of the planet is covered.
public static class ShieldShape
{
    private const float ProbeDistance = 12.5f;

    // generators: xyz = position, w = strength. coverage and protection get 0..1000 per vertex, as the shader counts them.
    public static void Calculate(Vector3[] vertices, Vector4[] generators, int generatorCount, float planetRadius, float altitude,
        float blend, float scale, Vector3[] outVertices, Vector3[] outNormals, out uint coverage, out uint protection)
    {
        var coverageSum = 0;
        var protectionSum = 0;
        var reach = planetRadius * 0.5f;

        var list = new System.Collections.Generic.List<Source>(generatorCount);
        for (var i = 0; i < generatorCount; i++)
        {
            var g = generators[i];
            if (g.w < 0.001f)
            {
                continue;
            }
            var k = (g.w * 0.25f + 0.75f) * blend;
            var cutoff = reach * (g.w + k);
            list.Add(new Source { X = g.x, Y = g.y, Z = g.z, W = g.w, PerReach = 1f / (reach * g.w), K = k, HalfPerK = 0.5f / k, CutoffSquared = cutoff * cutoff });
        }
        var sources = list.ToArray();

        // The work is shared between the processor cores
        Parallel.For(0, vertices.Length, () => (coverage: 0, protection: 0), (v, _, sum) =>
        {
            float x = vertices[v].x, y = vertices[v].y, z = vertices[v].z;
            var inverse = InverseLength(x, y, z);
            x *= inverse;
            y *= inverse;
            z *= inverse;

            // Two directions along the surface
            float ax, ay, az;
            if (Math.Abs(y) < 0.999999f)
            {
                var n = InverseLength(-z, 0f, x);
                ax = -z * n;
                ay = 0f;
                az = x * n;
            }
            else
            {
                var n = InverseLength(y, -x, 0f);
                ax = y * n;
                ay = -x * n;
                az = 0f;
            }
            var bx = ay * z - az * y;
            var by = az * x - ax * z;
            var bz = ax * y - ay * x;
            var bn = InverseLength(bx, by, bz);
            bx *= bn;
            by *= bn;
            bz *= bn;

            float sx = x * planetRadius, sy = y * planetRadius, sz = z * planetRadius;
            float dax = ax * ProbeDistance, day = ay * ProbeDistance, daz = az * ProbeDistance;
            float dbx = bx * ProbeDistance, dby = by * ProbeDistance, dbz = bz * ProbeDistance;

            var a0 = Field(sx - dax, sy - day, sz - daz, sources);
            var a1 = Field(sx + dax, sy + day, sz + daz, sources);
            var b0 = Field(sx - dbx, sy - dby, sz - dbz, sources);
            var b1 = Field(sx + dbx, sy + dby, sz + dbz, sources);
            var center = Field(sx, sy, sz, sources);

            // Height above the ground, and the slope from the four neighbouring points
            var height = altitude * center;
            float px = x * height + sx, py = y * height + sy, pz = z * height + sz;
            var slopeA = (altitude * a0 - altitude * a1) * 0.04f;
            var slopeB = (altitude * b0 - altitude * b1) * 0.04f;
            float nx = x + ax * slopeA + bx * slopeB, ny = y + ay * slopeA + by * slopeB, nz = z + az * slopeA + bz * slopeB;
            var nn = InverseLength(nx, ny, nz);

            var length = (float)Math.Sqrt(px * px + py * py + pz * pz);
            if (length < planetRadius + 4.5f)
            {
                px *= 0.96f;
                py *= 0.96f;
                pz *= 0.96f;
                length = (float)Math.Sqrt(px * px + py * py + pz * pz);
            }
            var above = Clamp01((length - (planetRadius - 5f)) * 0.1f);
            var neighbours = (altitude * a0 + altitude * a1 + altitude * b0 + altitude * b1) / altitude;
            var covered = center * 0.5f + neighbours * 0.125f;

            outVertices[v] = new Vector3(px * scale, py * scale, pz * scale);
            outNormals[v] = new Vector3(nx * nn, ny * nn, nz * nn);
            sum.coverage += (int)(Clamp01(covered * 1.005f - 0.0025f) * 1000f + 0.5f);
            sum.protection += (int)(above * 1000f + 0.5f);
            return sum;
        }, sum =>
        {
            Interlocked.Add(ref coverageSum, sum.coverage);
            Interlocked.Add(ref protectionSum, sum.protection);
        });

        coverage = (uint)coverageSum;
        protection = (uint)protectionSum;
    }

    // Per generator values that are the same for every vertex
    private struct Source
    {
        public float X, Y, Z, W, PerReach, K, HalfPerK, CutoffSquared;
    }

    // Strength of the shield at one point on the ground: a smooth maximum of all generators, then sharpened
    private static float Field(float x, float y, float z, Source[] sources)
    {
        var total = 0f;
        for (var i = 0; i < sources.Length; i++)
        {
            ref var g = ref sources[i];
            float dx = x - g.X, dy = y - g.Y, dz = z - g.Z;
            var squared = dx * dx + dy * dy + dz * dz;
            if (squared >= g.CutoffSquared)
            {
                continue; // too far away to change the total
            }
            var distance = (float)Math.Sqrt(squared) * g.PerReach;
            var near = 1f - distance * distance;
            var value = (Clamp01(distance) * (1f - distance - near) + near) * g.W;
            var h = Clamp01(0.5f - (value - total) * g.HalfPerK);
            total = g.K * h * (1f - h) + (h * (total - value) + value);
            if (total >= 1f)
            {
                return 1f; // the total never goes down again, and is cut off at 1
            }
        }

        total = Clamp01(total);
        total = total * total * (total * -2f + 3f);
        return total * total * total;
    }

    private static float InverseLength(float x, float y, float z)
    {
        return 1f / (float)Math.Sqrt(x * x + y * y + z * z);
    }

    private static float Clamp01(float value)
    {
        // Written so that NaN becomes 0, as it does on the graphics card
        return value > 0f ? value < 1f ? value : 1f : 0f;
    }
}

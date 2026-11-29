using System;
using System.Linq;
using Rimbara.Interaction;
using UnityEngine;

public static class Step3VerifySpread
{
    public static string Main()
    {
        FirePoint[] fires = UnityEngine.Object.FindObjectsByType<FirePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OrderBy(f => f.Slot)
            .ToArray();
        if (fires.Length != 10) throw new Exception("Expected 10 fires, found " + fires.Length);
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) throw new Exception("Active terrain is missing.");
        Bounds bounds = terrain.terrainData.bounds;
        Vector3 min = terrain.transform.position + bounds.min;
        Vector3 max = terrain.transform.position + bounds.max;
        for (int i = 0; i < fires.Length; i++)
        {
            Vector3 p = fires[i].transform.position;
            if (p.x < min.x + 8f || p.x > max.x - 8f || p.z < min.z + 8f || p.z > max.z - 8f)
                throw new Exception("Fire " + fires[i].Slot + " is outside the safe terrain margin at " + p);
            for (int j = i + 1; j < fires.Length; j++)
            {
                Vector3 q = fires[j].transform.position;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z)) < 10f)
                    throw new Exception("Fires " + fires[i].Slot + " and " + fires[j].Slot + " are closer than 10m.");
            }
        }
        return "OK: " + string.Join(" | ", fires.Select(f => f.Slot + "(" + f.transform.position.x.ToString("0.0") + "," + f.transform.position.z.ToString("0.0") + ")"));
    }
}

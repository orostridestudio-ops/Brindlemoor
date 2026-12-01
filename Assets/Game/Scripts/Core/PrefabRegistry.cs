using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    [CreateAssetMenu(menuName = "Brindlemoor/Prefab Registry", fileName = "PrefabRegistry")]
    public class PrefabRegistry : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public Entity prefab;
        }

        public PlayerController player;
        public List<Entry> entries = new List<Entry>();

        Dictionary<string, Entity> map;
        int mapOf = -1;         // how many entries the map was made from (an entry added in the Editor makes it again)
        readonly object mapLock = new object();

        /// <summary>
        /// The prefab of an id. Also asked from the level generator's worker threads: the map is made whole under a lock
        /// and only then put in place, so no thread ever reads one half made.
        /// </summary>
        public Entity Get(string id)
        {
            var m = map;
            if (m == null || mapOf != entries.Count)
            {
                lock (mapLock)
                {
                    m = map;
                    if (m == null || mapOf != entries.Count)
                    {
                        var made = new Dictionary<string, Entity>();
                        foreach (var e in entries) if (e != null && e.prefab != null && !string.IsNullOrEmpty(e.id)) made[e.id] = e.prefab;
                        map = m = made;
                        mapOf = entries.Count;
                    }
                }
            }
            return id != null && m.TryGetValue(id, out var p) ? p : null;
        }
    }
}

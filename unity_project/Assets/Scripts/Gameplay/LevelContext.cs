using System.Collections.Generic;
using IceCreamWorld.Characters;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>Everything a step needs: stage objects, the dessert, the chef, rating and owned items.</summary>
    public class LevelContext
    {
        public string Mode;
        public int Level;
        public Transform Stage;          // root for this level's objects (destroyed on restart)
        public StepRunner Runner;
        public StarTracker Stars = new();
        public HashSet<string> Owned = new();
        public CharacterRig Chef;
        public Dessert Dessert;

        /// <summary>Named anchors on the counter (left, centre, right, back...).</summary>
        public readonly Dictionary<string, Vector3> Spots = new();

        /// <summary>Free-form state shared between steps (chosen fruit, mixture colour...).</summary>
        public readonly Dictionary<string, object> Bag = new();

        public Vector3 Spot(string name) => Spots.TryGetValue(name, out var p) ? p : Vector3.zero;

        public T Get<T>(string key, T fallback = default) =>
            Bag.TryGetValue(key, out var v) && v is T t ? t : fallback;

        public void Set(string key, object value) => Bag[key] = value;

        public bool Owns(string itemId) => Owned.Contains(itemId);
    }
}

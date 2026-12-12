using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Kind star rating: start at 3, lose one per wrong customer order and one
    /// per three steps where the child got stuck (needed repeated hints),
    /// never below 1. Finishing a level always earns stars.
    /// </summary>
    public class StarTracker
    {
        int _stuckSteps, _mistakes;

        public void StuckOnStep() => _stuckSteps++;
        public void Mistake() => _mistakes++;

        public int Stars
        {
            get
            {
                int lost = _mistakes + _stuckSteps / 3;
                return Mathf.Clamp(3 - lost, 1, 3);
            }
        }
    }
}

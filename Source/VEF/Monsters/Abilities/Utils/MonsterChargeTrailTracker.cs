using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace VEF.Monsters
{
    public class MonsterChargeTrailTracker
    {
        private bool initialized;
        private bool left = true;
        private Vector3 lastPosition;
        private float distanceToNextStep;

        public void Advance(Vector3 position, Vector3 initialDirection, float spacing, Action<Vector3, Vector3, bool> emit)
        {
            spacing = Mathf.Max(0.1f, spacing);
            if (!initialized)
            {
                initialized = true;
                lastPosition = position;
                distanceToNextStep = spacing;
                emit(position, initialDirection, left);
                left = !left;
                return;
            }

            var segment = position - lastPosition;
            float remaining = segment.magnitude;
            if (remaining < 0.0001f)
                return;
            var direction = segment / remaining;
            int emitted = 0;
            while (remaining >= distanceToNextStep && emitted < 16)
            {
                lastPosition += direction * distanceToNextStep;
                remaining -= distanceToNextStep;
                emit(lastPosition, direction, left);
                left = !left;
                distanceToNextStep = spacing;
                emitted++;
            }
            distanceToNextStep = emitted == 16 ? spacing : distanceToNextStep - remaining;
            lastPosition = position;
        }
    }
}
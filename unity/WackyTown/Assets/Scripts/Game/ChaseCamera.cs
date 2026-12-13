using UnityEngine;

namespace WackyTown.Game
{
    // Follows a car from behind and above, in the car's own frame, so it turns over with the car on the loops.
    public sealed class ChaseCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 9f;   // metres behind the car
        public float height = 3.2f;   // metres above the car, along its up
        public float lookAhead = 3f;  // metres in front of the car that the camera looks at
        public float smooth = 6f;     // how quickly it catches up

        bool snapped;

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 want = target.position - target.forward * distance + target.up * height;
            if (!snapped)
            {
                transform.position = want;
                snapped = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, want, k);
            }

            Vector3 look = target.position + target.forward * lookAhead;
            transform.rotation = Quaternion.LookRotation(look - transform.position, target.up);
        }
    }
}

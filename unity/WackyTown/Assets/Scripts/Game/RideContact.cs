using UnityEngine;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // Defer game events until the scene has finished resolving all contacts.
    public sealed class RideContact : MonoBehaviour
    {
        internal Car Car;
        internal int Order;
        internal NativeRide Ride;

        void OnCollisionEnter(Collision hit)
        {
            if (hit.contactCount == 0 || hit.collider.gameObject.layer == NativeRide.DeckLayer) return;
            RideContact other = hit.rigidbody != null ? hit.rigidbody.GetComponent<RideContact>() : null;
            if (other != null && other.Order < Order) return;
            float impulse = hit.impulse.magnitude / 1000f;
            if (impulse <= 2f) return;
            Ride.Queue(Car, other != null ? other.Car : null, impulse, hit.GetContact(0).point);
        }
    }
}

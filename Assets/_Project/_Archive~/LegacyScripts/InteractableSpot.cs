using UnityEngine;

namespace CC.Systems.Room
{
    public class InteractableSpot : MonoBehaviour
    {
        [SerializeField] private string spotId;
        [SerializeField] private RoomSpotType spotType;
        [SerializeField] private string displayName = "Spot";
        [SerializeField] private Transform characterStandPoint;

        public string SpotId => spotId;
        public RoomSpotType SpotType => spotType;
        public string DisplayName => displayName;

        public Vector3 StandPosition => characterStandPoint != null 
            ? characterStandPoint.position 
            : transform.position;

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(StandPosition, 0.4f);
            Gizmos.DrawLine(transform.position, StandPosition);
        }
    }
}

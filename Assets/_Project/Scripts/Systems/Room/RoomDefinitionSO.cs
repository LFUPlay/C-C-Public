using UnityEngine;

namespace CC.Systems.Room
{
    [System.Serializable]
    public enum RoomSpotType
    {
        DevDesk,
        ArtistDesk,
        KitchenStove,
        KitchenFridge,
        LivingSofa,
        BedroomBed,
        Custom
    }

    [System.Serializable]
    public struct RoomSpotData
    {
        public string spotId;
        public RoomSpotType spotType;
        public Vector2 localPosition;
        public string displayName;
    }

    [CreateAssetMenu(fileName = "NewRoom", menuName = "C&C/Data/Room Definition", order = 20)]
    public class RoomDefinitionSO : ScriptableObject
    {
        [Header("Room Identity")]
        public string roomId;
        public string roomName;
        [TextArea(2, 3)]
        public string description;

        [Header("Camera Framing")]
        public Vector3 cameraPosition = new Vector3(0, 0, -10);
        public float orthographicSize = 5f;

        [Header("Room Bounds")]
        public Vector2 roomSize = new Vector2(16f, 9f);
        public Color floorColor = new Color(0.2f, 0.2f, 0.25f);

        [Header("Interactable & Activity Spots")]
        public RoomSpotData[] defaultSpots;
    }
}

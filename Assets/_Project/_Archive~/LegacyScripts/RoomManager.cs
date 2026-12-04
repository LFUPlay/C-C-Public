using System.Collections.Generic;
using UnityEngine;
using CC.Core;

namespace CC.Systems.Room
{
    public class RoomManager : MonoBehaviour
    {
        public static RoomManager Instance { get; private set; }

        [Header("Room Definitions")]
        [SerializeField] private List<RoomDefinitionSO> availableRooms = new List<RoomDefinitionSO>();
        [SerializeField] private string defaultRoomId = "room_studio";

        [Header("Camera Control")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private float cameraSmoothSpeed = 5f;

        [Header("Runtime State")]
        [SerializeField] private string currentRoomId;
        private RoomDefinitionSO currentRoom;
        private Vector3 targetCameraPos;
        private float targetOrthoSize = 5f;

        // Registered spots in the scene
        private readonly Dictionary<RoomSpotType, InteractableSpot> registeredSpots = new Dictionary<RoomSpotType, InteractableSpot>();
        private bool hasSearchedSpots = false;

        public string CurrentRoomId => currentRoomId;
        public RoomDefinitionSO CurrentRoom => currentRoom;
        public IReadOnlyList<RoomDefinitionSO> AvailableRooms => availableRooms;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            RefreshSpots();

            if (!string.IsNullOrEmpty(defaultRoomId))
            {
                SwitchToRoom(defaultRoomId, instant: true);
            }
        }

        public void RefreshSpots()
        {
            registeredSpots.Clear();
            hasSearchedSpots = true;
            var spots = FindObjectsByType<InteractableSpot>(FindObjectsSortMode.None);
            foreach (var spot in spots)
            {
                RegisterSpot(spot);
            }
        }

        private void Update()
        {
            if (mainCamera == null) return;

            // Smoothly move camera towards target room view
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position, 
                targetCameraPos, 
                UnityEngine.Time.deltaTime * cameraSmoothSpeed
            );

            if (mainCamera.orthographic)
            {
                mainCamera.orthographicSize = Mathf.Lerp(
                    mainCamera.orthographicSize, 
                    targetOrthoSize, 
                    UnityEngine.Time.deltaTime * cameraSmoothSpeed
                );
            }
        }

        public void RegisterSpot(InteractableSpot spot)
        {
            if (spot == null) return;
            registeredSpots[spot.SpotType] = spot;
        }

        public Vector3 GetSpotPosition(RoomSpotType spotType)
        {
            if (!hasSearchedSpots)
            {
                RefreshSpots();
            }

            if (registeredSpots.TryGetValue(spotType, out var spot))
            {
                return spot.StandPosition;
            }
            return Vector3.zero;
        }

        public void SwitchToRoom(string roomId, bool instant = false)
        {
            var room = availableRooms.Find(r => r.roomId == roomId);
            if (room == null)
            {
                Debug.LogWarning($"[RoomManager] Room with id '{roomId}' not found!");
                return;
            }

            currentRoomId = roomId;
            currentRoom = room;
            targetCameraPos = room.cameraPosition;
            targetOrthoSize = room.orthographicSize;

            if (instant && mainCamera != null)
            {
                mainCamera.transform.position = targetCameraPos;
                if (mainCamera.orthographic)
                {
                    mainCamera.orthographicSize = targetOrthoSize;
                }
            }

            EventBus.TriggerRoomChanged(roomId);
            Debug.Log($"[RoomManager] 🚪 Switched to room: {room.roomName} ({roomId})");
        }
    }
}

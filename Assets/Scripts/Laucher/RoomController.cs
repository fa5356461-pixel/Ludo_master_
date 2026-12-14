using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class RoomController : MonoBehaviourPunCallbacks
{
    private string id = "";

    [SerializeField] private TMP_InputField id_field;
    [SerializeField] private TMP_InputField name;
    [SerializeField] private TMP_Text errormsg;

    public static int player_id;
    public static string playername;

    // Defaults to the original four-player room size.
    // Set this to 2 before creating a room to create a two-player match.
    public static byte desiredRoomSize = 4;

    private bool arenaLoadRequested;

    public static void SetRoomSize(int playerCount)
    {
        if (playerCount == 2 || playerCount == 4)
        {
            desiredRoomSize = (byte)playerCount;
        }
        else
        {
            Debug.LogWarning("Room size must be either 2 or 4 players.");
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public void CreateMyRoom()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            ShowMessage("Not connected to Photon. Please wait and try again.");
            return;
        }

        if (!TryReadRoomDetails())
            return;

        arenaLoadRequested = false;

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = desiredRoomSize,
            PublishUserId = true,
            IsVisible = true,
            PlayerTtl = 120000,
            EmptyRoomTtl = 0
        };

        PhotonNetwork.CreateRoom(id, options, TypedLobby.Default);
        ShowMessage("Creating room...");
    }

    public void JoinARoomo()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            ShowMessage("Not connected to Photon. Please wait and try again.");
            return;
        }

        if (!TryReadRoomDetails())
            return;

        arenaLoadRequested = false;
        PhotonNetwork.JoinRoom(id);
        ShowMessage("Joining room...");
    }

    private bool TryReadRoomDetails()
    {
        if (id_field == null || string.IsNullOrWhiteSpace(id_field.text))
        {
            ShowMessage("Please enter a room code.");
            return false;
        }

        id = id_field.text.Trim();

        playername = name != null && !string.IsNullOrWhiteSpace(name.text)
            ? name.text.Trim()
            : "Player";

        PhotonNetwork.NickName = playername;
        return true;
    }

    public override void OnCreatedRoom()
    {
        Debug.Log("Room created: " + PhotonNetwork.CurrentRoom.Name);
        ShowMessage("Room created: " + PhotonNetwork.CurrentRoom.Name);
    }

    public override void OnJoinedRoom()
    {
        Player[] players = PhotonNetwork.PlayerList;
        player_id = -1;

        // Photon returns the room's players ordered by ActorNumber.
        // Assign the same seat number consistently on every client.
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
            {
                player_id = i + 1;
                break;
            }
        }

        if (player_id < 1)
        {
            ShowMessage("Could not assign a player seat. Please rejoin.");
            PhotonNetwork.LeaveRoom();
            return;
        }

        Debug.Log("Joined room " + PhotonNetwork.CurrentRoom.Name +
                  " as player " + player_id);
        ShowMessage("Joined room: " + PhotonNetwork.CurrentRoom.Name +
                    " | Player " + player_id + " of " +
                    PhotonNetwork.CurrentRoom.MaxPlayers);

        TryLoadArenaWhenFull();
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning("Join room failed (" + returnCode + "): " + message);
        ShowMessage("Join failed: " + message);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning("Create room failed (" + returnCode + "): " + message);
        ShowMessage("Create room failed: " + message);
    }

    public override void OnPlayerEnteredRoom(Player other)
    {
        Debug.Log("Player entered room: " + other.NickName);
        TryLoadArenaWhenFull();
    }

    public override void OnPlayerLeftRoom(Player other)
    {
        Debug.Log("Player left room: " + other.NickName);
        ShowMessage(other.NickName + " left the room.");
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        TryLoadArenaWhenFull();
    }

    private void TryLoadArenaWhenFull()
    {
        if (!PhotonNetwork.InRoom ||
            !PhotonNetwork.IsMasterClient ||
            PhotonNetwork.CurrentRoom == null ||
            arenaLoadRequested)
        {
            return;
        }

        if (PhotonNetwork.CurrentRoom.PlayerCount >= PhotonNetwork.CurrentRoom.MaxPlayers)
        {
            arenaLoadRequested = true;
            LoadArena();
        }
    }

    private void LoadArena()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogError("Only the Master Client can load the Ludo arena.");
            arenaLoadRequested = false;
            return;
        }

        Debug.Log("Loading Ludogame for " + PhotonNetwork.CurrentRoom.PlayerCount + " players.");
        PhotonNetwork.LoadLevel("Ludogame");
    }

    private void ShowMessage(string message)
    {
        if (errormsg != null)
            errormsg.text = message;

        Debug.Log(message);
    }
}
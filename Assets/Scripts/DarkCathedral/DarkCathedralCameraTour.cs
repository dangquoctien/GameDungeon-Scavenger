using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Lets artists inspect each chamber of the Dark Cathedral scene from its overview camera.</summary>
[RequireComponent(typeof(Camera))]
public sealed class DarkCathedralCameraTour : MonoBehaviour
{
    [SerializeField] float moveSharpness = 3.2f;
    [SerializeField] float turnSharpness = 4f;
    Camera view;
    Vector3 overviewPosition;
    Quaternion overviewRotation;
    float overviewSize;
    Vector3 destinationPosition;
    Quaternion destinationRotation;
    float destinationSize;
    Vector3 velocity;

    static readonly Vector3[] Rooms =
    {
        new Vector3(-26,0,0),   // 1 Sable Grotto
        new Vector3(-7,0,0),    // 2 Drowned Vestibule
        new Vector3(14,0,0),    // 3 Grand Nave
        new Vector3(34,0,-5),   // 4 Maintenance Crypt
        new Vector3(34,0,13),   // 5 Black Mirror Vestry
        new Vector3(14,0,26),   // 6 Graveyard Cloister
        new Vector3(-10,0,26),  // 7 Ossuary
        new Vector3(14,0,-20),  // 8 Reliquary Pit
        new Vector3(-10,0,-17)  // 9 Sarcophagus Gallery
    };

    void Awake()
    {
        view = GetComponent<Camera>();
        overviewPosition = transform.position;
        overviewRotation = transform.rotation;
        overviewSize = view.orthographicSize;
        destinationPosition = overviewPosition;
        destinationRotation = overviewRotation;
        destinationSize = overviewSize;
    }

    void Update()
    {
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (!DigitPressed(i + 1)) continue;
            FocusRoom(i);
        }
        if (DigitPressed(0)) ReturnToOverview();

        transform.position = Vector3.SmoothDamp(transform.position, destinationPosition, ref velocity, 1f / moveSharpness);
        transform.rotation = Quaternion.Slerp(transform.rotation, destinationRotation, Time.deltaTime * turnSharpness);
        view.orthographicSize = Mathf.Lerp(view.orthographicSize, destinationSize, Time.deltaTime * moveSharpness);
    }

    void FocusRoom(int index)
    {
        Vector3 center = Rooms[index];
        float height = index == 2 ? 27f : 18f;
        float depth = index == 2 ? 22f : 15f;
        destinationPosition = center + new Vector3(0f, height, depth);
        destinationRotation = Quaternion.LookRotation(center - destinationPosition, Vector3.up);
        destinationSize = index == 2 ? 14f : 10f;
    }

    void ReturnToOverview()
    {
        destinationPosition = overviewPosition;
        destinationRotation = overviewRotation;
        destinationSize = overviewSize;
    }

    static bool DigitPressed(int digit)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        switch (digit)
        {
            case 0: return Keyboard.current.digit0Key.wasPressedThisFrame || Keyboard.current.numpad0Key.wasPressedThisFrame;
            case 1: return Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame;
            case 2: return Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame;
            case 3: return Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame;
            case 4: return Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame;
            case 5: return Keyboard.current.digit5Key.wasPressedThisFrame || Keyboard.current.numpad5Key.wasPressedThisFrame;
            case 6: return Keyboard.current.digit6Key.wasPressedThisFrame || Keyboard.current.numpad6Key.wasPressedThisFrame;
            case 7: return Keyboard.current.digit7Key.wasPressedThisFrame || Keyboard.current.numpad7Key.wasPressedThisFrame;
            case 8: return Keyboard.current.digit8Key.wasPressedThisFrame || Keyboard.current.numpad8Key.wasPressedThisFrame;
            case 9: return Keyboard.current.digit9Key.wasPressedThisFrame || Keyboard.current.numpad9Key.wasPressedThisFrame;
        }
        return false;
#else
        return Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + digit));
#endif
    }
}

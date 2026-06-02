using UnityEngine;

public class GameEventsManager : MonoBehaviour
{
    public static GameEventsManager instance { get; private set; }
    public InputEvents inputEvents;
    public UIEvents uIEvents;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            inputEvents = new InputEvents();
            uIEvents = new UIEvents();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}

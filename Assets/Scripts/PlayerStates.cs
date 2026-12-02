using UnityEngine;

public class PlayerStates : MonoBehaviour, IObserverPlayerState
{
    int _ballPosition;
    [SerializeField] GameObject[] balls;
    [SerializeField] Transform transBallPosition;
    public IObservablePlayerState _obs;

    public void Awake()
    {
        _obs = GetComponent<IObservablePlayerState>();
        if (_obs != null)
        {
            _obs.Suscribe(this);
        }
    }

    private void Start()
    {
        transBallPosition.position = balls[0].transform.position;
    }

    void Update()
    {
        BallPosition();
    }

    void BallPosition()
    {
        for (int i = 0; i < balls.Length; i++)
        {
            if (_ballPosition == i)
            {
                transBallPosition.position = balls[i].transform.position;
            }
        }
    }

    public void States()
    {
        Vector3 currentVelocity = Vector3.zero;
        for (int i = 0; i < balls.Length; i++)
        {
            if (balls[i] != null && balls[i].activeInHierarchy)
            {
                var activeBody = balls[i].GetComponent<Rigidbody>();
                if (activeBody != null)
                {
                    currentVelocity = activeBody.velocity;
                }
                break;
            }
        }

        for (int i = 0; i < balls.Length; i++)
        {
            if (i == _ballPosition)
            {
                balls[i].SetActive(true);

                var mov = balls[i].GetComponent<MovPlayer>();
                if (mov != null)
                {
                    mov.PrepareAfterSwitch(transBallPosition.position, currentVelocity);
                }
                else
                {
                    balls[i].transform.position = transBallPosition.position;
                    var body = balls[i].GetComponent<Rigidbody>();
                    if (body != null)
                    {
                        body.velocity = currentVelocity;
                        body.angularVelocity = Vector3.zero;
                        body.WakeUp();
                    }
                }
            }
            else
            {
                balls[i].SetActive(false);
            }
        }
    }

    public void ChangeState(int states)
    {
        for (int i = 0; i < balls.Length; i++)
        {
            if (states == i)
            {
                _ballPosition = i;
                Debug.Log(_ballPosition + " Posicion de la bola");
                States();

                if (TutorialManager.Instance != null)
                {
                    if (i == 1)
                    {
                        TutorialManager.Instance.CompleteBounce();
                    }
                    else if (i == 2)
                    {
                        TutorialManager.Instance.CompleteSpike();
                    }
                }
            }
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class IsometricCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Posicionamento")]
    public Vector3 offset = new Vector3(1000f, 1000f, -1000f);

    [Header("Follow")]
    public float smoothSpeed = 10f;
    public bool lookAtTarget = true;

    [Header("Ângulo Isométrico")]
    public Vector3 isometricRotation = new Vector3(30f, -45f, 0f);

    void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        transform.rotation = Quaternion.Euler(isometricRotation);
        FindTarget();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        target = null;
        FindTarget();
    }

    void FindTarget()
    {
        if (target != null) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) target = player.transform;
    }

    void LateUpdate()
    {
        if (target == null) { FindTarget(); if (target == null) return; }

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.unscaledDeltaTime);

        if (lookAtTarget)
            transform.LookAt(target.position);
    }
}
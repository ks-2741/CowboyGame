using System;
using System.Collections;
using UnityEngine;

public class IntroCutscene : MonoBehaviour
{
    [Serializable]
    public class Gunslinger
    {
        public EnemyAI enemy;
        public Transform gun; // pose it AIMING in the scene
    }

    [Header("Objects")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject introScene; // actor and intro camera
    [SerializeField] private Transform actor;
    [SerializeField] private Transform walkEnd;
    [SerializeField] private Gunslinger[] gunslingers;

    [Header("Cameras")]
    [SerializeField] private GameObject openingCam; // shown first
    [SerializeField] private GameObject followCam;  // IntroCam behind the actor
    [SerializeField] private float openingDuration = 3f;

    [Header("Timing")]
    [SerializeField] private float walkTime = 4f;
    [SerializeField] private float stareTime = 0.8f;
    [SerializeField] private float turnTime = 0.6f;
    [SerializeField] private float aimHoldTime = 1.2f;
    [SerializeField] private float graceTime = 1.5f; // before enemies can act

    [Header("Gun")]
    [SerializeField] private float loweredAngle = 70f;
    [SerializeField] private KeyCode skipKey = KeyCode.Space;

    private Quaternion[] aimRotations;
    private bool playing;

    // Start, not Awake, so enemies have already found the player
    private void Start()
    {
        aimRotations = new Quaternion[gunslingers.Length];

        for (int i = 0; i < gunslingers.Length; i++)
        {
            gunslingers[i].enemy.enabled = false; // no moving or shooting
            aimRotations[i] = gunslingers[i].gun.localRotation;
            gunslingers[i].gun.localRotation =
                aimRotations[i] * Quaternion.Euler(loweredAngle, 0f, 0f);
        }

        player.SetActive(false);
        introScene.SetActive(true);
        playing = true;
        StartCoroutine(Play());
    }

    // Used by the dev cheats
    public void Skip()
    {
        if (!playing) return;
        StopAllCoroutines();
        StartCoroutine(BeginGame());
    }

    private void Update()
    {
        if (playing && Input.GetKeyDown(skipKey))
        {
            StopAllCoroutines();
            StartCoroutine(BeginGame());
        }
    }

    private IEnumerator Play()
    {
        // Opening shot runs while the scene plays
        followCam.SetActive(false);
        openingCam.SetActive(true);

        // Wait for the clapperboard to finish
        while (TakeManager.Slating) yield return null;
        Debug.Log($"Intro starting (take {TakeManager.Take}, timeScale {Time.timeScale})");

        StartCoroutine(SwitchCamera());

        // 1. Walk into the bar
        Vector3 start = actor.position;
        for (float t = 0f; t < walkTime; t += Time.deltaTime)
        {
            actor.position = Vector3.Lerp(start, walkEnd.position, t / walkTime);
            yield return null;
        }
        actor.position = walkEnd.position;

        yield return new WaitForSeconds(stareTime);

        // 2. Gunslingers turn and raise their guns
        var from = new Quaternion[gunslingers.Length];
        var to = new Quaternion[gunslingers.Length];

        for (int i = 0; i < gunslingers.Length; i++)
        {
            Transform body = gunslingers[i].enemy.transform;
            Vector3 look = actor.position - body.position;
            look.y = 0f;
            from[i] = body.rotation;
            to[i] = Quaternion.LookRotation(look);
        }

        for (float t = 0f; t < turnTime; t += Time.deltaTime)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / turnTime);
            for (int i = 0; i < gunslingers.Length; i++)
            {
                gunslingers[i].enemy.transform.rotation = Quaternion.Slerp(from[i], to[i], p);
                gunslingers[i].gun.localRotation = Quaternion.Slerp(
                    aimRotations[i] * Quaternion.Euler(loweredAngle, 0f, 0f), aimRotations[i], p);
            }
            yield return null;
        }

        yield return new WaitForSeconds(aimHoldTime);
        yield return BeginGame();
    }

    private IEnumerator SwitchCamera()
    {
        yield return new WaitForSeconds(openingDuration);
        if (!playing) yield break; // cutscene already ended
        openingCam.SetActive(false);
        followCam.SetActive(true);
    }

    private IEnumerator BeginGame()
    {
        playing = false;

        for (int i = 0; i < gunslingers.Length; i++)
            gunslingers[i].gun.localRotation = aimRotations[i];

        openingCam.SetActive(false);
        followCam.SetActive(false);
        introScene.SetActive(false);
        player.SetActive(true);

        // Give the player a moment before the fight
        yield return new WaitForSeconds(graceTime);

        foreach (Gunslinger g in gunslingers)
            if (g.enemy != null) g.enemy.enabled = true;
    }
}
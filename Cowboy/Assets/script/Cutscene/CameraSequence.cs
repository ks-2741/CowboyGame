using System;
using System.Collections;
using UnityEngine;

public class CameraSequence : MonoBehaviour
{
    [Serializable]
    public class Shot
    {
        public string name;
        public Camera camera;      // starts where you place it in the scene
        public Transform endPoint; // where it moves to
        public float moveTime = 3f;
        public float holdTime = 0.5f;
    }

    [SerializeField] private Shot[] shots; // plays from top to bottom

    private void Awake()
    {
        foreach (Shot shot in shots) shot.camera.gameObject.SetActive(false);
    }

    public IEnumerator Play()
    {
        for (int i = 0; i < shots.Length; i++)
        {
            Shot shot = shots[i];

            // Cut to this camera (works even if several shots share one camera)
            foreach (Shot other in shots) other.camera.gameObject.SetActive(false);
            shot.camera.gameObject.SetActive(true);

            if (shot.endPoint != null)
            {
                Transform cam = shot.camera.transform;
                Vector3 startPosition = cam.position;
                Quaternion startRotation = cam.rotation;

                for (float t = 0f; t < shot.moveTime; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.SmoothStep(0f, 1f, t / shot.moveTime);
                    cam.position = Vector3.Lerp(startPosition, shot.endPoint.position, p);
                    cam.rotation = Quaternion.Slerp(startRotation, shot.endPoint.rotation, p);
                    yield return null;
                }

                cam.SetPositionAndRotation(shot.endPoint.position, shot.endPoint.rotation);
            }

            // The next camera only starts after this one has stopped
            yield return new WaitForSecondsRealtime(shot.holdTime);
        }
        // The last camera stays on for the QTE
    }
}
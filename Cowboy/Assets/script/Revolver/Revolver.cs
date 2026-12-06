using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Revolver : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Bullet bulletPrefab;

    [Header("Gun")]
    [SerializeField] private int maxAmmo = 6;
    [SerializeField] private float timeBetweenShots = 0.35f;
    [SerializeField] private float reloadTime = 1.8f;
    [SerializeField] private float bulletSpeed = 80f;
    [SerializeField] private float aimRange = 200f;

    [Header("Audio")]
    [SerializeField] private AudioClip shotClip;
    [Range(0f, 1f)][SerializeField] private float shotVolume = 0.8f;

    public int Ammo { get; private set; }
    public bool IsReloading { get; private set; }
    public int ShotsFired { get; private set; }
    public int ShotsHit { get; private set; }
    public int ShotsMissed { get; private set; }

    private Transform owner;
    private AudioSource audioSource;
    private float nextShotTime;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        CharacterController body = GetComponentInParent<CharacterController>();
        owner = body != null ? body.transform : transform.root;
        Ammo = maxAmmo;

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D: same volume wherever the camera is
    }

    // A cutscene hiding the player stops the reload, so reset it
    private void OnDisable() => IsReloading = false;

    private void Update()
    {
        if (DevCheats.InfiniteAmmo) Ammo = maxAmmo;
        if (IsReloading) return;

        if (Input.GetKeyDown(KeyCode.R) && Ammo < maxAmmo)
            StartCoroutine(Reload());
        else if (Input.GetMouseButtonDown(0) && Time.time >= nextShotTime)
        {
            if (Ammo > 0) Shoot();
            else Debug.Log("Click! Press R to reload.");
        }
    }

    private void Shoot()
    {
        Ammo--;
        ShotsFired++;
        nextShotTime = Time.time + timeBetweenShots;

        PlayShotSound();

        // Find what the centre of the screen is looking at
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 aimPoint = ray.GetPoint(aimRange);
        if (Bullet.FindHit(ray.origin, ray.direction, aimRange, owner, out RaycastHit hit)
            && hit.distance > 1.5f)
            aimPoint = hit.point;

        Vector3 direction = (aimPoint - muzzle.position).normalized;
        Bullet bullet = Instantiate(bulletPrefab, muzzle.position, Quaternion.LookRotation(direction));
        bullet.Launch(bulletSpeed, owner, this);

        Debug.Log($"Ammo: {Ammo}/{maxAmmo}");
    }

    private void PlayShotSound()
    {
        if (shotClip == null) return;

        audioSource.pitch = Random.Range(0.95f, 1.05f); // slight variation so it doesn't sound repetitive
        audioSource.PlayOneShot(shotClip, shotVolume);
    }

    private IEnumerator Reload()
    {
        IsReloading = true;
        Debug.Log("Reloading...");
        yield return new WaitForSeconds(reloadTime);
        Ammo = maxAmmo;
        IsReloading = false;
        Debug.Log("Reloaded");
    }

    public void RegisterResult(bool wasHit)
    {
        if (wasHit) ShotsHit++;
        else ShotsMissed++;
        Debug.Log($"Fired {ShotsFired} | Hit {ShotsHit} | Missed {ShotsMissed}");
    }
}
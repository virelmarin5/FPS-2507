using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class playerController : MonoBehaviour, IDamage, IPickupGun
{
    [SerializeField] CharacterController controller;
    [SerializeField] LayerMask ignorePlayer;

    [SerializeField] int HP;
    [SerializeField] int speed;
    [SerializeField] int sprintMod;
    [SerializeField] int jumpSpeed;
    [SerializeField] int jumpMax;
    [SerializeField] int gravity;

    [SerializeField] List<gunStats> gunInv = new List<gunStats>();
    [SerializeField] GameObject gunModel;

    [SerializeField] AudioClip[] audJump;
    [Range(0, 1)][SerializeField] float audJumpVol;
    [SerializeField] AudioClip[] audHurt;
    [Range(0, 1)][SerializeField] float audHurtVol;
    [SerializeField] AudioClip[] audStep;
    [Range(0, 1)][SerializeField] float audStepVol;

    int jumpCount;
    int HPOrig;
    int gunInvPos;

    float shootTimer;
    bool isSprinting;
    bool isPlayingSteps;
    bool isReloading = false;

    Vector3 moveDir;
    Vector3 playerVel;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        HPOrig = HP;
        spawnPlayer();
    }

    // Update is called once per frame
    void Update()
    {
        if (!gamemanager.instance.isPaused)
            movement();

        sprint();
    }

    void movement()
    {

        if (controller.isGrounded)
        {
            playerVel.y = 0;
            jumpCount = 0;

            if(moveDir.magnitude > .3f && !isPlayingSteps)
            {
                StartCoroutine(playSteps());
            }
        }

        moveDir = Input.GetAxis("Horizontal") * transform.right + Input.GetAxis("Vertical") * transform.forward;
        controller.Move(moveDir.normalized * speed * Time.deltaTime);

        jump();

        controller.Move(playerVel * Time.deltaTime);
        playerVel.y -= gravity * Time.deltaTime;

        shootTimer += Time.deltaTime;

        if (Input.GetButtonDown("Fire1") && gunInv.Count > 0 && !isReloading && gunInv[gunInvPos].ammoCur > 0 && shootTimer > gunInv[gunInvPos].shootRate)
            shoot();

        if (gunInv.Count > 0)
            Debug.DrawRay(Camera.main.transform.position, Camera.main.transform.forward * gunInv[gunInvPos].shootDist, Color.red);

        selectGun();
        reload();
    }

    public void reload()
    {
        if (Input.GetButtonDown("Reload") && !isReloading && gunInv.Count > 0 && gunInv[gunInvPos].ammoCur < gunInv[gunInvPos].ammoMax)
        {
            StartCoroutine(displayReloadUI());
        }
    }

    private IEnumerator displayReloadUI()
    {
        isReloading = true;
        audiomanager.instance.audPlayer.PlayOneShot(gunInv[gunInvPos].reloadSound, gunInv[gunInvPos].shootSoundVol);

        gamemanager.instance.reloadUI.SetActive(true);
        float elapsed = 0f;

        while (elapsed < gunInv[gunInvPos].reloadTime)
        {
            elapsed += Time.deltaTime;
            gamemanager.instance.reloadBar.fillAmount = elapsed / gunInv[gunInvPos].reloadTime;
            yield return null;
        }
        gamemanager.instance.reloadUI.SetActive(false);

        gunInv[gunInvPos].ammoCur = gunInv[gunInvPos].ammoMax;

        updateGunUI();

        isReloading = false;
    }

    void sprint()
    {
        if (Input.GetButtonDown("Sprint"))
        {
            isSprinting = true;
            speed *= sprintMod;
        }
        else if (Input.GetButtonUp("Sprint"))
        {
            isSprinting = false;
            speed /= sprintMod;
        }
    }

    IEnumerator playSteps()
    {
        isPlayingSteps = true;
        audiomanager.instance.audPlayer.PlayOneShot(audStep[Random.Range(0, audStep.Length)], audStepVol);

        if (isSprinting)
        {
            yield return new WaitForSeconds(.3f);
        }
        else
        {
            yield return new WaitForSeconds(.5f);
        }

        isPlayingSteps = false;
    }

    void jump()
    {
        if (Input.GetButtonDown("Jump") && jumpCount < jumpMax)
        {
            audiomanager.instance.audPlayer.PlayOneShot(audJump[Random.Range(0, audJump.Length)], audJumpVol);
            playerVel.y = jumpSpeed;
            jumpCount++;
        }
    }

    void shoot()
    {
        shootTimer = 0;
        gunInv[gunInvPos].ammoCur--;
        audiomanager.instance.audPlayer.PlayOneShot(gunInv[gunInvPos].shootSound[Random.Range(0, gunInv[gunInvPos].shootSound.Length)], gunInv[gunInvPos].shootSoundVol);

        updateGunUI();

        RaycastHit hit;
        if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out hit, gunInv[gunInvPos].shootDist, ~ignorePlayer))
        {
            //Debug.Log("Hit: " + hit.collider.name);
            Instantiate(gunInv[gunInvPos].hitEffect, hit.point, Quaternion.identity);

            IDamage dmg = hit.transform.GetComponent<IDamage>();
            if (dmg != null)
                dmg.takeDamage(gunInv[gunInvPos].shootDamage);
        }
    }

    public void takeDamage(int amount)
    {
        HP -= amount;
        updatePlayerUI();
        StartCoroutine(flashDamage());
        audiomanager.instance.audPlayer.PlayOneShot(audHurt[Random.Range(0, audHurt.Length)], audHurtVol);

        if (HP <= 0)
        {
            gamemanager.instance.youLose();
        }
    }

    public void updatePlayerUI()
    {
        gamemanager.instance.playerHPBar.fillAmount = (float)HP / HPOrig;
    }

    public void updateGunUI()
    {
        if (gunInv.Count > 0)
        {
            gamemanager.instance.ammoCur.text = gunInv[gunInvPos].ammoCur.ToString("f0");
            gamemanager.instance.ammoMax.text = gunInv[gunInvPos].ammoMax.ToString("f0");
            gamemanager.instance.activeGun.sprite = gunInv[gunInvPos].sprite;
        }
    }

    IEnumerator flashDamage()
    {
        gamemanager.instance.playerDamageScreen.SetActive(true);
        yield return new WaitForSeconds(0.1f);
        gamemanager.instance.playerDamageScreen.SetActive(false);
    }

    public void getGunStats(gunStats gun)
    {
        gunInv.Add(gun);
        gunInvPos = gunInv.Count - 1;
        changeGun();
    }

    void changeGun()
    {
        gunModel.GetComponent<MeshFilter>().sharedMesh = gunInv[gunInvPos].gunModel.GetComponent<MeshFilter>().sharedMesh;
        gunModel.GetComponent<MeshRenderer>().sharedMaterial = gunInv[gunInvPos].gunModel.GetComponent<MeshRenderer>().sharedMaterial;

        updateGunUI();
    }

    void selectGun()
    {
        if (Input.GetAxis("Mouse ScrollWheel") > 0 && gunInvPos < gunInv.Count - 1)
        {
            gunInvPos++;
            changeGun();
        }
        else if (Input.GetAxis("Mouse ScrollWheel") < 0 && gunInvPos > 0)
        {
            gunInvPos--;
            changeGun();
        }
    }

    public void spawnPlayer()
    {
        controller.transform.position = gamemanager.instance.playerSpawnPos.transform.position;
        Physics.SyncTransforms();
        HP = HPOrig;
        updatePlayerUI();
    }
}
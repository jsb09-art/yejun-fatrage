using UnityEngine;

namespace YJ
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public Transform head;   // 피치/슬라이드 적용 노드

        // 스탯
        public float maxHp = 120f, hp;
        public float maxArmor = 0f, armor = 0f;
        public float maxStamina = 100f, stamina;

        // 이동 파라미터
        public float walkSpeed = 6.2f;
        public float sprintMul = 1.6f;
        public float jumpSpeed = 7.2f;
        public float gravity = 20f;

        CharacterController cc;
        float yaw, pitch;
        float vy;
        float slideT;
        float baseCamY;

        public bool IsSprinting { get; private set; }
        public Vector3 Center => transform.position + Vector3.up * 0.9f;

        public void Setup()
        {
            cc = GetComponent<CharacterController>();
            hp = maxHp; stamina = maxStamina;
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            if (head != null) baseCamY = head.localPosition.y;
        }

        public void ResetForRun(Vector3 spawn)
        {
            maxHp = 120f + Game.I.mods.maxHpBonus;
            maxArmor = Game.I.mods.maxArmorBonus;
            hp = maxHp; armor = maxArmor; stamina = maxStamina;
            vy = 0f;
            Teleport(spawn);
        }

        public void Teleport(Vector3 pos)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            vy = 0f;
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing) return;
            Look();
            Move();
            RegenStamina();
            Interaction();
        }

        void Interaction()
        {
            var it = Interactable.Nearest(Center);
            if (it != null)
            {
                string msg = it.CanInteract ? it.Prompt : it.LockedPrompt;
                if (string.IsNullOrEmpty(msg)) { Game.I.hud.HidePrompt(); return; }
                Game.I.hud.ShowPrompt(msg, it.CanInteract);
                if (it.CanInteract && Input.GetKeyDown(KeyCode.F)) it.Interact();
            }
            else Game.I.hud.HidePrompt();
        }

        void Look()
        {
            float s = Game.I.sensitivity;
            yaw += Input.GetAxisRaw("Mouse X") * s;
            pitch -= Input.GetAxisRaw("Mouse Y") * s;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            float dt = Time.deltaTime;
            bool grounded = cc.isGrounded;
            if (grounded && vy < 0f) vy = -2f;

            float ix = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            float iz = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            Vector3 wish = (transform.right * ix + transform.forward * iz);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            float speed = walkSpeed * Game.I.mods.moveMul;

            // 질주 (달리기)
            bool sprinting = Input.GetKey(KeyCode.LeftShift) && wish.sqrMagnitude > 0.05f && stamina > 1f;
            IsSprinting = sprinting;
            if (sprinting) { speed *= sprintMul; stamina -= 24f * dt; }

            // 슬라이드 (Ctrl, 지상 & 이동중)
            bool sliding = Input.GetKey(KeyCode.LeftControl) && grounded && wish.sqrMagnitude > 0.1f;
            slideT = Mathf.MoveTowards(slideT, sliding ? 1f : 0f, dt * 6f);
            if (sliding) speed *= 1.3f;
            if (head != null)
                head.localPosition = new Vector3(head.localPosition.x,
                    Mathf.Lerp(baseCamY, baseCamY - 0.5f, slideT), head.localPosition.z);

            Vector3 horiz = wish * speed;

            // 점프 (단일)
            if (grounded && Input.GetKeyDown(KeyCode.Space))
                vy = jumpSpeed;

            vy -= gravity * dt;
            Vector3 vel = horiz + Vector3.up * vy;
            cc.Move(vel * dt);
        }

        void RegenStamina()
        {
            if (!Input.GetKey(KeyCode.LeftShift))
                stamina = Mathf.Min(maxStamina, stamina + 18f * Time.deltaTime);
        }

        public void Hurt(float dmg)
        {
            if (Game.I.State != GameState.Playing) return;
            if (armor > 0f)
            {
                float a = Mathf.Min(armor, dmg);
                armor -= a; dmg -= a;
            }
            hp -= dmg;
            Game.I.hud.FlashDamage();
            Game.I.Shake(5f);
            if (hp <= 0f) { hp = 0f; Game.I.OnPlayerDead(); }
        }

        public void Heal(float amt)
        {
            hp = Mathf.Min(maxHp, hp + amt);
        }
    }
}

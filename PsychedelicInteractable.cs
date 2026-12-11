using System;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Component attached to every native TLDPsychedelics world item.
    internal sealed class PsychedelicInteractable : MonoBehaviour
    {
        public string DefId;
        public int Charges;
        public bool IsLit;
        /// Strain index (0=Hybrid, 1=Sativa, 2=Indica) for cannabis items, or art/color index (0..2) for tabs/nitrous.
        public int Variant;

        [NonSerialized] public PsychedelicItemDef Def;
        [NonSerialized] public Transform VisualRoot;
        [NonSerialized] public GameObject DynamicAccent;
        [NonSerialized] public MeshRenderer[] StrainRenderers;
        [NonSerialized] public Light EmberLight;
        [NonSerialized] public ParticleSystem EmberSmoke;
        [NonSerialized] public pickupable Pickup;
        [NonSerialized] public tosaveitemscript ToSave;

        private bool _initialized;
        private float _emberGlowTimer;

        private void Awake()
        {
            Pickup = GetComponent<pickupable>();
            ToSave = GetComponent<tosaveitemscript>();
        }

        private void Start()
        {
            EnsureInitialized();
            var mpBytes = PsychedelicMpBridge.GetItemState(gameObject);
            if (mpBytes != null && mpBytes.Length >= 2)
                ApplyState(mpBytes);
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            PsychedelicItemRegistry.Init();
            if (Def == null && !string.IsNullOrEmpty(DefId))
                Def = PsychedelicItemRegistry.Get(DefId);
            if (Def != null)
                PsychedelicItemVisuals.BuildVisuals(this);
        }

        private void Update()
        {
            if (_emberGlowTimer > 0f)
            {
                _emberGlowTimer -= Time.deltaTime;
                if (EmberLight != null)
                    EmberLight.intensity = IsLit ? (0.45f + Mathf.Sin(Time.time * 9f) * 0.10f) : 0f;

                if (_emberGlowTimer <= 0f)
                {
                    if (Def != null && Def.Kind == PsychedelicItemKind.WeedJoint)
                        PsychedelicItemVisuals.SetJointEmber(DynamicAccent, EmberLight, EmberSmoke, IsLit, puffing: false);
                    else if (Def != null && Def.Kind == PsychedelicItemKind.MethPipe && EmberLight != null)
                        EmberLight.enabled = false;
                }
            }
            else if (EmberLight != null && IsLit && Def != null && Def.Kind == PsychedelicItemKind.WeedJoint)
            {
                EmberLight.intensity = 0.24f + Mathf.Sin(Time.time * 4.5f) * 0.04f;
            }
        }

        public void FlashJointEmber(float sec)
        {
            IsLit = true;
            _emberGlowTimer = sec;
            PsychedelicItemVisuals.SetJointEmber(DynamicAccent, EmberLight, EmberSmoke, true, puffing: true);
        }

        public void FlashMethTorch(float sec)
        {
            _emberGlowTimer = sec;
            if (EmberLight != null)
            {
                EmberLight.enabled = true;
                EmberLight.intensity = 0.65f;
            }
        }

        public void RefreshDynamicVisuals()
        {
            if (Def == null) return;

            if (StrainRenderers != null && StrainRenderers.Length > 0)
            {
                var mat = PsychedelicItemVisuals.GetStrainBudMaterial(Variant);
                for (int i = 0; i < StrainRenderers.Length; i++)
                {
                    if (StrainRenderers[i] != null && mat != null)
                        StrainRenderers[i].sharedMaterial = mat;
                }
            }

            switch (Def.Kind)
            {
                case PsychedelicItemKind.WeedBong:
                case PsychedelicItemKind.WeedPipe:
                    if (DynamicAccent != null) DynamicAccent.SetActive(Charges > 0);
                    break;

                case PsychedelicItemKind.WeedJoint:
                    PsychedelicItemVisuals.SetJointEmber(DynamicAccent, EmberLight, EmberSmoke, IsLit, _emberGlowTimer > 0f);
                    if (VisualRoot != null)
                    {
                        float ratio = Mathf.Clamp(Charges / 5f, 0.42f, 1.0f);
                        VisualRoot.localScale = new Vector3(1f, 1f, ratio);
                    }
                    break;

                case PsychedelicItemKind.LsdTab:
                    if (DynamicAccent != null)
                    {
                        var r = DynamicAccent.GetComponent<MeshRenderer>();
                        if (r != null) r.sharedMaterial = PsychedelicItemVisuals.GetBlotterMaterial(Variant);
                    }
                    if (VisualRoot != null)
                    {
                        float sx = Charges >= 3 ? 1.48f : (Charges == 2 ? 1.24f : 1.0f);
                        VisualRoot.localScale = new Vector3(sx, 1f, 1f);
                    }
                    break;

                case PsychedelicItemKind.WeedEdible:
                    if (DynamicAccent != null)
                    {
                        float sz = Charges <= 1 ? 0.52f : 1.0f;
                        DynamicAccent.transform.localScale = new Vector3(0.068f, 0.022f, 0.068f * sz);
                        DynamicAccent.transform.localPosition = new Vector3(0f, 0.004f, Charges <= 1 ? -0.015f : 0f);
                    }
                    break;

                case PsychedelicItemKind.LsdVial:
                    if (DynamicAccent != null)
                    {
                        float fill = Mathf.Clamp01(Charges / 6f);
                        DynamicAccent.SetActive(fill > 0.01f);
                        DynamicAccent.transform.localScale = new Vector3(0.029f, 0.024f * Mathf.Max(0.2f, fill), 0.029f);
                        DynamicAccent.transform.localPosition = new Vector3(0f, -0.024f + fill * 0.014f, 0f);
                    }
                    break;

                case PsychedelicItemKind.Shrooms:
                    if (VisualRoot != null)
                    {
                        float s = Mathf.Clamp(0.65f + Charges * 0.14f, 0.65f, 1.15f);
                        VisualRoot.localScale = new Vector3(s, s, s);
                    }
                    break;

                case PsychedelicItemKind.Cocaine:
                    if (DynamicAccent != null)
                    {
                        float fill = Mathf.Clamp(Charges / 4f, 0.25f, 1f);
                        DynamicAccent.transform.localScale = new Vector3(0.036f, 0.007f * fill, 0.030f * fill);
                    }
                    break;

                case PsychedelicItemKind.Amphetamine:
                    if (DynamicAccent != null)
                    {
                        float fill = Mathf.Clamp(Charges / 4f, 0.3f, 1f);
                        DynamicAccent.transform.localScale = new Vector3(fill, 1f, 1f);
                    }
                    break;

                case PsychedelicItemKind.MethPipe:
                    if (DynamicAccent != null)
                    {
                        float fill = Mathf.Clamp01(Charges / 4f);
                        DynamicAccent.SetActive(fill > 0.01f);
                        DynamicAccent.transform.localScale = new Vector3(0.018f * Mathf.Max(0.4f, fill), 0.010f, 0.018f * Mathf.Max(0.4f, fill));
                    }
                    break;

                case PsychedelicItemKind.Nitrous:
                    if (DynamicAccent != null)
                    {
                        float bScale = Mathf.Clamp(0.45f + Charges * 0.20f, 0.50f, 1.15f);
                        DynamicAccent.transform.localScale = new Vector3(0.044f * bScale, 0.052f * bScale, 0.044f * bScale);
                    }
                    break;
            }
        }

        public byte[] SerializeState()
        {
            return new byte[]
            {
                (byte)Mathf.Clamp(Charges, 0, 255),
                (byte)(IsLit ? 1 : 0),
                (byte)Mathf.Clamp(Variant, 0, 255)
            };
        }

        public void ApplyState(byte[] data)
        {
            if (data == null || data.Length < 2) return;
            Charges = data[0];
            IsLit = data[1] != 0;
            if (data.Length >= 3) Variant = data[2];
            RefreshDynamicVisuals();
        }
    }
}

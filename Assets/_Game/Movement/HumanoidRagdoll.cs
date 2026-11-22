using System.Collections.Generic;
using UnityEngine;

namespace Game.Movement {
    internal sealed class HumanoidRagdoll {
        private sealed class Part {
            public Transform Bone;
            public Rigidbody Body;
            public Collider Collider;
            public Quaternion BoneRotationOffset;
        }

        private readonly Animator _animator;
        private readonly GameObject _root;
        private readonly Dictionary<HumanBodyBones, Part> _partsByBone = new();
        private readonly List<Part> _parts = new();

        public Vector3 HipsPosition => _partsByBone[HumanBodyBones.Hips].Body.position;
        public Vector3 InterpolatedHipsPosition => _partsByBone[HumanBodyBones.Hips].Body.transform.position;

        public HumanoidRagdoll(Animator animator, Collider playerCollider, Vector3 velocity, Vector3 forward) {
            _animator = animator;
            _root = new GameObject("Player Ragdoll");
            _root.layer = playerCollider.gameObject.layer;
            _root.transform.SetParent(playerCollider.transform, false);

            AddPart(HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.LastBone, 0.16f, 4f);
            AddPart(HumanBodyBones.Spine, HumanBodyBones.Neck, HumanBodyBones.Hips, 0.17f, 4f);
            AddPart(HumanBodyBones.Head, HumanBodyBones.LastBone, HumanBodyBones.Spine, 0.12f, 1f);
            AddLimb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.Spine, 0.065f);
            AddLimb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.Spine, 0.065f);
            AddLimb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.Hips, 0.09f);
            AddLimb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.Hips, 0.09f);

            for (var i = 0; i < _parts.Count; i++) {
                var part = _parts[i];
                Physics.IgnoreCollision(part.Collider, playerCollider);
                for (var j = 0; j < i; j++) Physics.IgnoreCollision(part.Collider, _parts[j].Collider);
                part.Body.linearVelocity = Vector3.ClampMagnitude(velocity, 5f);
            }

            var hips = _partsByBone[HumanBodyBones.Hips].Body;
            hips.AddTorque(Vector3.Cross(Vector3.up, forward) * 4f, ForceMode.VelocityChange);
            _animator.enabled = false;
        }

        private void AddLimb(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, HumanBodyBones parent, float radius) {
            AddPart(upper, lower, parent, radius, 1.5f);
            AddPart(lower, end, upper, radius * 0.8f, 1f);
        }

        private void AddPart(HumanBodyBones boneId, HumanBodyBones endId, HumanBodyBones parentId, float radius, float mass) {
            var bone = _animator.GetBoneTransform(boneId);
            if (bone == null) return;

            var end = endId == HumanBodyBones.LastBone ? null : _animator.GetBoneTransform(endId);
            if (end == null && boneId == HumanBodyBones.Spine) end = _animator.GetBoneTransform(HumanBodyBones.Head);
            var segment = end == null ? Vector3.zero : end.position - bone.position;
            var rotation = segment.sqrMagnitude > 0.0001f
                ? Quaternion.FromToRotation(Vector3.up, segment.normalized)
                : bone.rotation;
            var partObject = new GameObject(boneId.ToString());
            partObject.layer = _root.layer;
            partObject.transform.SetParent(_root.transform, false);
            partObject.transform.SetPositionAndRotation(bone.position, rotation);

            var collider = partObject.AddComponent<CapsuleCollider>();
            collider.radius = radius;
            collider.height = Mathf.Max(2f * radius, segment.magnitude);
            collider.center = Vector3.up * (segment.magnitude * 0.5f);
            var body = partObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.8f;
            body.angularDamping = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            if (_partsByBone.TryGetValue(parentId, out var parent)) {
                var joint = partObject.AddComponent<CharacterJoint>();
                joint.connectedBody = parent.Body;
                joint.axis = Vector3.up;
                joint.swingAxis = Vector3.right;
                joint.lowTwistLimit = new SoftJointLimit { limit = -25f };
                joint.highTwistLimit = new SoftJointLimit { limit = 25f };
                joint.swing1Limit = new SoftJointLimit { limit = 55f };
                joint.swing2Limit = new SoftJointLimit { limit = 35f };
                joint.enableProjection = true;
            }

            var part = new Part {
                Bone = bone,
                Body = body,
                Collider = collider,
                BoneRotationOffset = Quaternion.Inverse(rotation) * bone.rotation
            };
            _partsByBone.Add(boneId, part);
            _parts.Add(part);
        }

        public void ApplyPose() {
            foreach (var part in _parts) {
                var body = part.Body.transform;
                part.Bone.SetPositionAndRotation(body.position, body.rotation * part.BoneRotationOffset);
            }
        }

        public void Stop() {
            _root.SetActive(false);
            Object.Destroy(_root);
            _animator.enabled = true;
            _animator.Rebind();
        }
    }
}

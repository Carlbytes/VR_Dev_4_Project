<<<<<<< HEAD
# VR Dev 4 Animation Project
**Author:** Carl Byrne

---

=======
>>>>>>> 1a9777299931c52dfbe94541062d1a1f7273cd0c
## Controls

| Action | Input |
| :--- | :--- |
| **Move** | `WASD` |
| **Sprint** | `Shift` |
| **Jump** | `Space` |
| **Light Sword Swing** | `Left Click` or `2` |
| **Heavy Sword Swing** | `Right Click` or `3` |
| **Raise Sword** | `R` or `1` |
| **Toggle Ragdoll** | `Q` |
<<<<<<< HEAD

---

## Character Creation: Who I Wanted to Recreate

I initially struggled with character creation inside **MakeHuman**, but after a few redesigns I settled on a character inspired by **He-Man**.

![He-Man Inspired Character](readmeDocuments/heManImage.png)

The character was designed and shaped in MakeHuman before being exported to **Blender** to build the skeleton, rigging, and custom animations.

---

## The Bones & Weight Painting

Like any human, He-Man contains a skeleton of bones—though he has far fewer than the average person. Even if it makes him look a little rigid at times, the rig is still capable of performing a full range of animations.

![Character Bone Hierarchy](readmeDocuments/hemanSkeleton.png)

The rig was built by parenting bones together into a linked hierarchy, with the **pelvis** acting as the root bone and the rest of the skeleton branching off from it.

I ran into some trouble getting the weight painting right on the sword. My solution was to heavily weight it to the hand bone:

![Hand Weight Painting](readmeDocuments/swordWeight.png)

In the end, the sword very much felt like a part of him (because it literally is). If I were to redo this step, I would keep the sword as a separate object so he could drop it when entering ragdoll mode.

---

## Custom Animations

I created several animations in Blender, with these two being the ones I am most proud of:
* **Sword Raise**
* **Light Sword Swing**

> **Demo Videos:**  
> * [Watch Animation](readmeDocuments/HeManAnimation.mp4)

---

## Animator Layers: A Small Forest of Animations

For the Unity Animator Controller, I split the animations across **two layers** to create a small forest of animations.

### Layer 1: The Big Tree (Base Layer)
This layer controls the core locomotion—idle, walking, running, and jumping—the essentials for any third-person game.

![Base Layer Animator Tree](readmeDocuments/MainTreeImage.png)

### Layer 2: My Personal Tree (Attack Layer)
This layer contains all of the custom combat animations imported from Blender.

![Attack Layer Animator Tree](readmeDocuments/PersonalTreeImage.png)

### Why Two Layers?
Using an **Upper-Body Avatar Mask** on the second layer allows two animations to play simultaneously (for example, swinging the sword while running). This creates a much more fluid gameplay loop instead of forcing the player to stop moving just to attack.

---

## Blend Tree

I designed a **1D Blend Tree** so the sword swing animation dynamically swaps depending on whether the character is idle/walking or sprinting. Driven by the player's `Speed` parameter, it blends between the light swing and the heavy two-handed swing to create a charging swing attack.

![Attack Blend Tree](readmeDocuments/swordBlending.png)

---

## Ragdoll Physics

Finally, I implemented a toggleable **ragdoll system**. Pressing `Q` disables standard character controls and switches the individual bones to physics-driven rigidbodies that interact with the environment while carrying the player's movement momentum through the fall.

![Ragdoll Physics Showcase](readmeDocuments/HeManRagdoll.png)
=======
>>>>>>> 1a9777299931c52dfbe94541062d1a1f7273cd0c

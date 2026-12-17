# Pose table for the victory dance mannequins.
# Units: standing height = 100, y up from the floor, x right (viewer's right).
# r* = the character's RIGHT side (viewer's left), l* = the character's LEFT side.
# face: 0 = looking at the camera, -1 = looking to the viewer's left, 1 = viewer's right.
# order: draw order (later = in front).

$DefaultOrder = @('lleg', 'rleg', 'torso', 'larm', 'rarm')

$Poses = [ordered]@{
  # ---------- sheet A ----------
  'A1_Akimbo' = @{ src = 'start'; face = 0; desc = 'hands on hips'
    j = @{ head = @(1, 92); neck = @(0.5, 84)
      rsho = @(-11, 81); relb = @(-20, 66); rhand = @(-8, 53)
      lsho = @(11, 81); lelb = @(20, 66); lhand = @(8, 53)
      rhip = @(-6, 50); rknee = @(-3, 27); rankle = @(2, 5); rtoe = @(-2, 0)
      lhip = @(7, 51); lknee = @(8, 27); lankle = @(9, 4); ltoe = @(14, 0) } }
  'A2_Point' = @{ src = '12s'; face = -1; desc = 'point across'
    j = @{ head = @(11.4, 91.5); neck = @(9.3, 83.5)
      rsho = @(0.3, 79.3); relb = @(-5.6, 65.4); rhand = @(-18.4, 71.5)
      lsho = @(15.2, 79.8); lelb = @(17.3, 66.5); lhand = @(6.1, 56.2)
      rhip = @(-0.8, 45.2); rknee = @(-12.0, 28.2); rankle = @(-7.2, 3.7); rtoe = @(-13.6, 0)
      lhip = @(9.3, 45.2); lknee = @(4.5, 26.6); lankle = @(7.2, 3.2); ltoe = @(14.1, 0.5) } }
  'A3_Flamingo' = @{ src = '13s'; face = 0; desc = 'knee up, arm over head'; order = @('lleg', 'torso', 'rleg', 'larm', 'rarm')
    j = @{ head = @(-2.7, 90.4); neck = @(-2.7, 83.5)
      rsho = @(-9.6, 81.4); relb = @(-18.6, 92.6); rhand = @(-27.1, 77.1)
      lsho = @(3.2, 81.4); lelb = @(10.6, 72.9); lhand = @(1.6, 76.1)
      rhip = @(-9.0, 51.1); rknee = @(-31.4, 47.3); rankle = @(-19.1, 23.9); rtoe = @(-27.1, 18.1)
      lhip = @(0.5, 50.5); lknee = @(-1.1, 31.4); lankle = @(0, 4.8); ltoe = @(2.1, 0) } }
  'A4_CrouchReach' = @{ src = '14s'; face = -1; desc = 'deep forward crouch'; order = @('lleg', 'larm', 'torso', 'rleg', 'rarm')
    j = @{ head = @(-17.6, 70.7); neck = @(-13.3, 64.4)
      rsho = @(-16.0, 59.0); relb = @(-16.0, 47.3); rhand = @(-23.9, 38.6)
      lsho = @(-5.3, 60.1); lelb = @(-8.0, 47.9); lhand = @(-4.3, 35.6)
      rhip = @(-1.1, 43.1); rknee = @(-3.7, 34.0); rankle = @(-10.6, 2.7); rtoe = @(-17.0, 0)
      lhip = @(5.9, 44.1); lknee = @(11, 22); lankle = @(12, 4); ltoe = @(16, 0) } }
  'A5_SidePresent' = @{ src = '15s'; face = -1; desc = 'hand on hip, arm out'
    j = @{ head = @(-8.0, 90.4); neck = @(-4.8, 84.0)
      rsho = @(-12.2, 80.9); relb = @(-17.6, 64.4); rhand = @(-9.6, 52.7)
      lsho = @(5.3, 82.1); lelb = @(12.2, 68.6); lhand = @(24.5, 69.7)
      rhip = @(-9.0, 45.2); rknee = @(-9.0, 26.6); rankle = @(-5.3, 4.3); rtoe = @(-9.6, 0)
      lhip = @(5.3, 45.2); lknee = @(16.5, 29.3); lankle = @(5.3, 5.9); ltoe = @(12.8, 0) } }
  'A6_DoubleFlex' = @{ src = '23s'; face = 0; desc = 'double biceps'
    j = @{ head = @(0, 92); neck = @(0, 84)
      rsho = @(-11, 81); relb = @(-25, 83); rhand = @(-24, 98)
      lsho = @(11, 81); lelb = @(25, 83); lhand = @(24, 98)
      rhip = @(-4, 49); rknee = @(-6, 27); rankle = @(-8, 4); rtoe = @(-13, 0)
      lhip = @(10, 51); lknee = @(10, 27); lankle = @(9, 4); ltoe = @(14, 0) } }
  'A7_KneeSquat' = @{ src = '30s'; face = 0; desc = 'squat, hands on knees'; order = @('torso', 'lleg', 'rleg', 'larm', 'rarm')
    j = @{ head = @(0, 67); neck = @(0, 60)
      rsho = @(-11, 57); relb = @(-20, 45); rhand = @(-16, 33)
      lsho = @(11, 57); lelb = @(20, 45); lhand = @(16, 33)
      rhip = @(-7, 36); rknee = @(-17, 30); rankle = @(-12, 4); rtoe = @(-17, 0)
      lhip = @(7, 36); lknee = @(17, 30); lankle = @(12, 4); ltoe = @(17, 0) } }
  'A8_LeanBack' = @{ src = '33s'; face = 0; desc = 'lean back, reach'
    j = @{ head = @(-15, 84); neck = @(-11, 77)
      rsho = @(-19, 74); relb = @(-28, 63); rhand = @(-32, 52)
      lsho = @(-4, 78); lelb = @(9, 76); lhand = @(23, 79)
      rhip = @(-5, 48); rknee = @(-12, 27); rankle = @(-7, 4); rtoe = @(-13, 0)
      lhip = @(6, 48); lknee = @(14, 28); lankle = @(12, 4); ltoe = @(18, 0) } }
  # ---------- sheet B ----------
  'B1_GrooveFist' = @{ src = '38s'; face = 1; desc = 'sway, fist by head'
    j = @{ head = @(7.4, 86.9); neck = @(4.8, 81.2)
      rsho = @(-4.8, 77.4); relb = @(-11.7, 64.7); rhand = @(-18.6, 79.0)
      lsho = @(11.2, 78.5); lelb = @(9.6, 62.0); lhand = @(1.1, 54.6)
      rhip = @(-5.9, 51.4); rknee = @(-6.9, 29.6); rankle = @(-6.4, 3.0); rtoe = @(-11.7, 0)
      lhip = @(4.8, 51.9); lknee = @(8.0, 28.5); lankle = @(6.4, 3.0); ltoe = @(11.7, 0) } }
  'B2_HandsOnHead' = @{ src = '39s'; face = 0; desc = 'hands on head'
    j = @{ head = @(0, 91); neck = @(0, 83.5)
      rsho = @(-11, 81); relb = @(-24, 89); rhand = @(-5, 100)
      lsho = @(11, 81); lelb = @(24, 89); lhand = @(5, 100)
      rhip = @(-7, 50); rknee = @(-8, 27); rankle = @(-8, 4); rtoe = @(-13, 0)
      lhip = @(7, 50); lknee = @(8, 27); lankle = @(8, 4); ltoe = @(13, 0) } }
  'B3_BowLegs' = @{ src = '39.25s'; face = 0; desc = 'bow-legged, elbows up'
    j = @{ head = @(0, 84); neck = @(0, 77)
      rsho = @(-11, 74); relb = @(-25, 75); rhand = @(-24, 60)
      lsho = @(11, 74); lelb = @(25, 75); lhand = @(24, 60)
      rhip = @(-8, 44); rknee = @(-19, 26); rankle = @(-12, 4); rtoe = @(-17, 0)
      lhip = @(8, 44); lknee = @(19, 26); lankle = @(12, 4); ltoe = @(17, 0) } }
  'B4_ArmsSpread' = @{ src = '42s'; face = 0; desc = 'arms spread wide'
    j = @{ head = @(-1.3, 90.4); neck = @(-1.9, 84.0)
      rsho = @(-12.0, 80.3); relb = @(-21.5, 75.0); rhand = @(-31.1, 71.8)
      lsho = @(7.7, 80.3); lelb = @(17.3, 75.0); lhand = @(27.9, 71.3)
      rhip = @(-8.8, 46.3); rknee = @(-18.4, 28.2); rankle = @(-14.1, 3.7); rtoe = @(-21.0, 0)
      lhip = @(3.5, 46.3); lknee = @(12.5, 28.7); lankle = @(14.1, 3.7); ltoe = @(20.5, 0) } }
  'B5_ApeBow' = @{ src = '43s'; face = 0; desc = 'bent over, arms hang'; order = @('lleg', 'rleg', 'torso', 'larm', 'rarm')
    j = @{ head = @(-1.9, 67.0); neck = @(-1.9, 61.7)
      rsho = @(-9.8, 63.8); relb = @(-7.7, 47.9); rhand = @(-1.9, 26.6)
      lsho = @(6.6, 63.8); lelb = @(4.0, 47.3); lhand = @(1.3, 26.6)
      rhip = @(-8.2, 40.4); rknee = @(-15.7, 26.6); rankle = @(-7.2, 3.2); rtoe = @(-11.4, 0)
      lhip = @(7.7, 40.4); lknee = @(15.2, 27.7); lankle = @(7.2, 4.3); ltoe = @(10.9, 1.1) } }
  'B6_Sumo' = @{ src = '44s'; face = 0; desc = 'wide squat'
    j = @{ head = @(-0.3, 68.1); neck = @(0.3, 60.6)
      rsho = @(-9.3, 58.5); relb = @(-17.8, 47.9); rhand = @(-6.6, 35.6)
      lsho = @(8.8, 59.0); lelb = @(16.8, 48.9); lhand = @(4.5, 35.6)
      rhip = @(-7.7, 31.9); rknee = @(-21.0, 26.6); rankle = @(-23.1, 3.2); rtoe = @(-26.3, 0)
      lhip = @(6.6, 31.9); lknee = @(20.5, 26.6); lankle = @(23.1, 3.2); ltoe = @(26.3, 0) } }
  'B7_BowTwist' = @{ src = '46s'; face = -1; desc = 'bent, arm flung back'
    j = @{ head = @(-5.3, 75.0); neck = @(-0.5, 69.7)
      rsho = @(-4.3, 67.6); relb = @(-12.8, 66.0); rhand = @(-22.9, 60.6)
      lsho = @(12.8, 69.1); lelb = @(17.6, 66.0); lhand = @(1.6, 58.5)
      rhip = @(0, 40.4); rknee = @(-5.9, 27.7); rankle = @(-3.2, 4.3); rtoe = @(-8.5, 0)
      lhip = @(11.7, 38.3); lknee = @(8.5, 23.4); lankle = @(4.3, 3.2); ltoe = @(9.6, 0) } }
  'B8_Palms' = @{ src = '24s'; face = 0; desc = 'palms forward'
    j = @{ head = @(0, 91); neck = @(0, 83.5)
      rsho = @(-11, 81); relb = @(-16, 67); rhand = @(-13, 80)
      lsho = @(11, 81); lelb = @(16, 67); lhand = @(13, 80)
      rhip = @(-7, 50); rknee = @(-3, 27); rankle = @(-9, 4); rtoe = @(-14, 0)
      lhip = @(7, 50); lknee = @(3, 27); lankle = @(9, 4); ltoe = @(14, 0) } }
}

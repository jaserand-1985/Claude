// The stunt park's tracks: felt-ribbon roads floating over the park, built piece by piece (see trackgeo.js).
// Speeds to design for: cars leave the start at 0, run 45 to 65 m/s on the straights and up to 80 maxed out.
// Crests bend at a radius of about speed^2 / 15 before a car takes off over them, loops want 30+ m/s going in.

// Far out past the countryside (and any bigger world to come), well beyond the camera's reach from town.
export const PARK = { x: 0, z: 12000, y: 0 };

export const STUNT_TRACKS = {
  loom: {
    name: 'Loop-de-Loom',
    at: [PARK.x + 300, 26, PARK.z - 520], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 130 },
      { t: 'T', ang: -70, r: 190, bank: 14 },
      { t: 'S', len: 50 },
      // a hill whose top throws fast cars into the air
      { t: 'S', len: 70, pitch: 10 },
      { t: 'S', len: 70, pitch: -10 },
      { t: 'S', len: 70, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 90, pad: true },
      { t: 'L', r: 14, shift: 15 },
      { t: 'S', len: 60 },
      { t: 'T', ang: 150, r: 55, bank: 24 },
      { t: 'CP' },
      // run-up, kicker, a gap, and a long landing that levels out
      { t: 'S', len: 70 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'G', len: 22, v: 38, hw: 9 },
      { t: 'S', len: 120, pitch: 0, hw: 9 },
      { t: 'S', len: 40 },
      // whoops
      { t: 'S', len: 30, pitch: 6 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 30, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 50 }, // settle after the whoops before the last bend
      { t: 'T', ang: -110, r: 90, bank: 30 },
      { t: 'S', len: 100 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  bobbin: {
    name: 'Bobbin Twister',
    at: [PARK.x - 390, 24, PARK.z + 325], yaw: 90, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 120 },
      { t: 'T', ang: 55, r: 160, bank: 12 },
      { t: 'S', len: 60 },
      // up a spiral round a giant cotton reel
      { t: 'S', len: 40, pitch: 4.5 },
      { t: 'T', ang: 360, r: 52, bank: 28, deco: 'reel' },
      { t: 'S', len: 40, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 50 },
      // over the lip (fast cars take off) and down the plunge
      { t: 'S', len: 60, pitch: -22 },
      { t: 'S', len: 30 },
      { t: 'S', len: 60, pitch: 0 },
      // two loops back to back
      { t: 'S', len: 60, pad: true },
      { t: 'L', r: 14, shift: 17 },
      { t: 'S', len: 45 },
      { t: 'L', r: 14, shift: 17 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a wall ride: a half turn banked nearly on its side
      { t: 'T', ang: -180, r: 46, bank: 62 },
      { t: 'S', len: 70 },
      // two jumps
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 24, v: 40, hw: 9 },
      { t: 'S', len: 90, pitch: 0, hw: 9 },
      { t: 'S', len: 40 },
      { t: 'S', len: 25, pitch: 7 },
      { t: 'G', len: 20, v: 38, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'T', ang: 100, r: 85, bank: 26 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  thimble: {
    name: 'Thimble Thunder',
    at: [PARK.x + 140, 30, PARK.z - 400], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 110 },
      { t: 'T', ang: 70, r: 140, bank: 16 },
      // up the long ramp to a banked hairpin at the top (over a long crest, with room to brake after it)
      { t: 'S', len: 50, pitch: 10 },
      { t: 'S', len: 150 },
      { t: 'S', len: 100, pitch: 0 },
      { t: 'S', len: 40 },
      { t: 'CP' },
      { t: 'T', ang: -150, r: 70, bank: 30 },
      { t: 'CP' },
      // the ski jump: down a steep slope, up a kicker, over a long gap and onto a slope going down
      { t: 'S', len: 50, pitch: -18 },
      { t: 'S', len: 50 },
      { t: 'S', len: 45, pitch: 8 },
      { t: 'G', len: 36, v: 46, deco: 'thimble', hw: 9 },
      { t: 'S', len: 110, pitch: -9, hw: 9 },
      { t: 'S', len: 60, pitch: 0 },
      // the giant loop
      { t: 'S', len: 60, pad: true },
      { t: 'L', r: 19, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a slalom of banked bends
      { t: 'T', ang: 50, r: 70, bank: 24 },
      { t: 'T', ang: -100, r: 70, bank: 24 },
      { t: 'T', ang: 50, r: 70, bank: 24 },
      { t: 'S', len: 50 },
      // stepping stones: two gaps with an island between
      { t: 'S', len: 25, pitch: 6 },
      { t: 'G', len: 18, v: 42, hw: 9 },
      { t: 'S', len: 35, pitch: 6, hw: 9 },
      { t: 'G', len: 18, v: 42, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      // a wall ride home
      { t: 'T', ang: 180, r: 50, bank: 60 },
      { t: 'S', len: 120 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  pincushion: {
    name: 'Pincushion Peak',
    at: [PARK.x - 530, 26, PARK.z - 675], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 110 },
      { t: 'T', ang: 60, r: 150, bank: 14 },
      { t: 'S', len: 60 },
      // up to the peak
      { t: 'S', len: 50, pitch: 9 },
      { t: 'S', len: 140 },
      { t: 'S', len: 90, pitch: 0 },
      { t: 'CP' },
      // the ridge: a thin ribbon of road along the top
      { t: 'S', len: 40, hw: 4.5 },
      { t: 'T', ang: 20, r: 200, bank: 8, hw: 4.5 },
      { t: 'T', ang: -40, r: 200, bank: 8, hw: 4.5 },
      { t: 'T', ang: 20, r: 200, bank: 8, hw: 4.5 },
      { t: 'S', len: 30, hw: 4.5 },
      { t: 'S', len: 30 },
      { t: 'CP' },
      // corkscrew down round a giant pincushion
      { t: 'S', len: 60, pitch: -4 },
      { t: 'T', ang: -450, r: 52, bank: 26, pitch: -4, deco: 'pincushion' },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'S', len: 30 },
      { t: 'CP' },
      // a speed pad into a loop, then a jump
      { t: 'S', len: 50, pad: true },
      { t: 'L', r: 15, shift: 16 },
      { t: 'S', len: 60 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 26, v: 42, hw: 9 },
      { t: 'S', len: 90, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'S', len: 30 },
      { t: 'T', ang: 120, r: 80, bank: 28 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  button: {
    name: 'Button Bounce',
    at: [PARK.x - 220, 26, PARK.z - 600], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 110 },
      // two camel humps: fast cars fly off the tops
      { t: 'S', len: 50, pitch: 12 },
      { t: 'S', len: 50, pitch: -12 },
      { t: 'S', len: 50, pitch: 12 },
      { t: 'S', len: 50, pitch: -12 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'T', ang: 90, r: 90, bank: 24 },
      // zigzag up the hill: two tight hairpins
      { t: 'S', len: 40, pitch: 4 },
      { t: 'T', ang: -180, r: 38, bank: 28 },
      { t: 'S', len: 60 },
      { t: 'T', ang: 180, r: 38, bank: 28 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'CP' },
      // hop down a staircase of islands held up by stacks of giant buttons
      { t: 'S', len: 70 },
      { t: 'G', len: 18, v: 40, hw: 9 },
      { t: 'S', len: 32, pitch: 0, deco: 'buttons', hw: 9 },
      { t: 'G', len: 18, v: 40, hw: 9 },
      { t: 'S', len: 32, pitch: 0, deco: 'buttons', hw: 9 },
      { t: 'G', len: 18, v: 40, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      // ride the wall round, then a loop
      { t: 'T', ang: -180, r: 48, bank: 60 },
      { t: 'S', len: 60, pad: true },
      { t: 'L', r: 16, shift: 17 },
      { t: 'S', len: 50 },
      // over the edge of the hill and down to the last bend
      { t: 'S', len: 50, pitch: -9 },
      { t: 'S', len: 100 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'S', len: 40 },
      { t: 'T', ang: 90, r: 90, bank: 24 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  zipper: {
    name: 'Zipper Zoom',
    at: [PARK.x - 452, 26, PARK.z - 650], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 140 },
      { t: 'T', ang: 18.8, r: 190, bank: 14 }, { t: 'CP' }, { t: 'T', r: 190, bank: 14, ang: 46.2 },
      { t: 'S', len: 20 }, { t: 'CP' }, { t: 'S', len: 40 },
      // the zip: a run of little humps that fast cars skip over
      { t: 'S', len: 14, pitch: 4 }, { t: 'S', len: 14, pitch: -4 },
      { t: 'S', len: 14, pitch: 4 }, { t: 'S', len: 14, pitch: -4 },
      { t: 'S', len: 14, pitch: 4 }, { t: 'S', len: 14, pitch: -4 },
      { t: 'S', len: 14, pitch: 4 }, { t: 'S', len: 14, pitch: -4 },
      { t: 'S', len: 40, pitch: 0 },
      { t: 'CP' },
      // a speed pad into a loop, then a bend the other way
      { t: 'S', len: 90, pad: true },
      { t: 'L', r: 15, shift: 16 },
      { t: 'S', len: 30 }, { t: 'CP' }, { t: 'S', len: 40 },
      { t: 'T', ang: -95, r: 85, bank: 24 },
      { t: 'CP' }, { t: 'S', len: 110 },
      { t: 'CP' },
      // a long sweeper, then a wide bend and a second, bigger zip
      { t: 'S', len: 80 },
      { t: 'T', ang: 44.7, r: 140, bank: 18 }, { t: 'CP' }, { t: 'T', r: 140, bank: 18, ang: 25.3 },
      { t: 'CP' },
      { t: 'T', ang: 60, r: 170, bank: 16 },
      { t: 'CP' }, { t: 'S', len: 80 },
      { t: 'S', len: 14, pitch: 5 }, { t: 'S', len: 14, pitch: -5 },
      { t: 'S', len: 14, pitch: 5 }, { t: 'S', len: 14, pitch: -5 },
      { t: 'S', len: 14, pitch: 5 }, { t: 'S', len: 14, pitch: -5 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      // a long bend the other way, a speed pad, then a gentle gap
      { t: 'T', ang: -32.8, r: 150, bank: 18 }, { t: 'CP' }, { t: 'T', r: 150, bank: 18, ang: -47.2 },
      { t: 'S', len: 50, pad: true },
      { t: 'S', len: 30, pitch: 10, hw: 9 },
      { t: 'G', len: 30, v: 36, hw: 9 },
      { t: 'S', len: 100, pitch: 0, hw: 9 },
      { t: 'CP' },
      // the run home: a straight, a jump, a long sweeping bend
      { t: 'S', len: 140 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'G', len: 24, v: 42, hw: 9 },
      { t: 'S', len: 30, pitch: 0, hw: 9 }, { t: 'CP' }, { t: 'S', hw: 9, len: 70 },
      { t: 'CP' },
      { t: 'T', ang: 103.5, r: 95, bank: 24 }, { t: 'CP' }, { t: 'T', r: 95, bank: 24, ang: 26.5 },
      { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  slalom: {
    name: 'Needle Slalom',
    at: [PARK.x + 190, 26, PARK.z - 514], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 120 },
      { t: 'T', ang: -26.3, r: 170, bank: 14 }, { t: 'CP' }, { t: 'T', r: 170, bank: 14, ang: -48.7 },
      { t: 'S', len: 30 }, { t: 'CP' }, { t: 'S', len: 50 },
      // a little rise to see the slalom from
      { t: 'S', len: 50, pitch: 5 },
      { t: 'S', len: 50, pitch: 0 },
      { t: 'CP' },
      { t: 'T', ang: 49.2, r: 200, bank: 14 }, { t: 'CP' }, { t: 'T', r: 200, bank: 14, ang: 10.8 },
      { t: 'S', len: 120 },
      { t: 'CP' },
      // the slalom: four tight banked bends, left and right, between giant needles
      { t: 'T', ang: 90, r: 34, bank: 30, deco: 'needle' },
      { t: 'S', len: 16 },
      { t: 'T', ang: -90, r: 34, bank: 30, deco: 'needle' },
      { t: 'S', len: 16 },
      { t: 'T', ang: 52.6, r: 34, bank: 30 }, { t: 'CP' }, { t: 'T', r: 34, bank: 30, ang: 37.4 },
      { t: 'S', len: 16 },
      { t: 'T', ang: -90, r: 34, bank: 30 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a wall ride, then a long wide bend and a second, tighter slalom between needles
      { t: 'T', ang: 180, r: 46, bank: 60 },
      { t: 'CP' },
      { t: 'T', ang: -62.6, r: 150, bank: 14 }, { t: 'CP' }, { t: 'T', r: 150, bank: 14, ang: -7.4 },
      { t: 'S', len: 90 },
      { t: 'CP' },
      { t: 'T', ang: -90, r: 30, bank: 28, deco: 'needle' },
      { t: 'S', len: 14 },
      { t: 'T', ang: 90, r: 30, bank: 28, deco: 'needle' },
      { t: 'S', len: 14 },
      { t: 'T', ang: -90, r: 30, bank: 28 },
      { t: 'S', len: 14 },
      { t: 'CP' }, { t: 'T', ang: 90, r: 30, bank: 28 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a long bend, then a speed pad, a loop and a jump
      { t: 'T', ang: -65.5, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: -24.5 },
      { t: 'S', len: 80 },
      { t: 'S', len: 60, pad: true }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'L', r: 15, shift: 16 },
      { t: 'S', len: 60 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 26, v: 42, hw: 9 },
      { t: 'CP' }, { t: 'S', len: 100, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'T', ang: -100, r: 90, bank: 26 },
      { t: 'S', len: 20 }, { t: 'CP' }, { t: 'S', len: 70 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  rolling: {
    name: 'Rolling Pin Hops',
    at: [PARK.x - 174, 26, PARK.z - 488], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 120 },
      { t: 'T', ang: 29.8, r: 150, bank: 14 }, { t: 'CP' }, { t: 'T', r: 150, bank: 14, ang: 30.2 },
      { t: 'S', len: 60 },
      // three big humps: a fast car flies off the top of each one
      { t: 'S', len: 40, pitch: 7 }, { t: 'S', len: 20, pitch: -7 }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'S', len: 40, pitch: 7 }, { t: 'S', len: 40, pitch: -7 },
      { t: 'S', len: 40, pitch: 7 }, { t: 'S', len: 40, pitch: -7 },
      { t: 'S', len: 40, pitch: 0 },
      { t: 'CP' },
      // a speed pad into a loop, then a long wide bend
      { t: 'S', len: 80, pad: true },
      { t: 'L', r: 16, shift: 18 },
      { t: 'S', len: 40 }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'T', ang: -81.3, r: 110, bank: 24 }, { t: 'CP' }, { t: 'T', r: 110, bank: 24, ang: -38.7 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // a long straight and a sweeper
      { t: 'S', len: 120 },
      { t: 'CP' },
      // a wide bend, then three more humps
      { t: 'T', ang: 54.6, r: 180, bank: 16 }, { t: 'CP' }, { t: 'T', r: 180, bank: 16, ang: 25.4 },
      { t: 'S', len: 100 },
      { t: 'S', len: 20, pitch: 7 }, { t: 'CP' }, { t: 'S', len: 20 }, { t: 'S', len: 40, pitch: -7 },
      { t: 'S', len: 40, pitch: 7 }, { t: 'CP' }, { t: 'S', len: 40, pitch: -7 },
      { t: 'S', len: 40, pitch: 7 }, { t: 'S', len: 40, pitch: -7 },
      { t: 'S', len: 40, pitch: 0 },
      // a speed pad into a gap, then a straight
      { t: 'S', len: 50, pad: true },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 24, v: 40, hw: 9 },
      { t: 'S', len: 100, pitch: 0, hw: 9 },
      { t: 'CP' },
      // a long bend the other way, then two jumps with a little island between them
      { t: 'T', ang: -22.3, r: 140, bank: 16 }, { t: 'CP' }, { t: 'T', r: 140, bank: 16, ang: -47.7 },
      { t: 'S', len: 60 },
      { t: 'S', len: 30, pitch: 6 },
      { t: 'G', len: 20, v: 40, hw: 9 },
      { t: 'S', len: 30, pitch: 5, hw: 9 },
      { t: 'G', len: 20, v: 40, hw: 9 },
      { t: 'S', len: 90, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'T', ang: 110, r: 90, bank: 26 },
      { t: 'CP' }, { t: 'S', len: 90 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  yoyo: {
    name: 'Yo-Yo Drop',
    at: [PARK.x - 526, 26, PARK.z - 519], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 130 },
      { t: 'T', ang: 25.1, r: 160, bank: 16 }, { t: 'CP' }, { t: 'T', r: 160, bank: 16, ang: 54.9 },
      // up to the lip of the drop
      { t: 'S', len: 20, pitch: 8 }, { t: 'CP' }, { t: 'S', len: 30 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      // the yo-yo drop: over the lip, down a steep plunge, then up into a big loop
      { t: 'S', len: 50, pitch: -30, deco: 'yoyo' },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 40, pitch: 0 },
      { t: 'S', len: 20, pad: true }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'L', r: 20, shift: 22 },
      { t: 'S', len: 50 },
      { t: 'CP' },
      // a long sweeper out, then a banked hairpin and a jump
      { t: 'S', len: 160 },
      { t: 'T', ang: 16.8, r: 160, bank: 18 }, { t: 'CP' }, { t: 'T', r: 160, bank: 18, ang: 43.2 },
      { t: 'S', len: 120 },
      { t: 'CP' },
      { t: 'T', ang: -180, r: 42, bank: 34 },
      { t: 'S', len: 60, pitch: 6 },
      { t: 'G', len: 30, v: 44, hw: 9 },
      { t: 'S', len: 100, pitch: 0, hw: 9 },
      // a wide sweeper with its edges open, a straight, then a stretch of road to the double jump
      { t: 'T', ang: 14.5, r: 200, bank: 14, rails: false }, { t: 'CP' }, { t: 'T', r: 200, bank: 14, rails: false, ang: 50.3 }, { t: 'CP' }, { t: 'T', r: 200, bank: 14, rails: false, ang: 5.2 },
      { t: 'S', len: 100, rails: false },
      { t: 'S', len: 60 },
      // a double jump: a ramp, a 20 m island, then a second gap
      { t: 'S', len: 30, pitch: 7, hw: 9 },
      { t: 'G', len: 20, v: 40, hw: 9 },
      { t: 'S', len: 20, pitch: 5, hw: 9 },
      { t: 'G', len: 20, v: 42, hw: 9 },
      { t: 'S', len: 60, pitch: 0, hw: 9 },
      { t: 'CP' },
      { t: 'T', ang: 61.4, r: 160, bank: 16 }, { t: 'CP' }, { t: 'T', r: 160, bank: 16, ang: 28.6 },
      { t: 'S', len: 120 },
      { t: 'CP' }, { t: 'T', ang: 100, r: 80, bank: 24 },
      { t: 'S', len: 40 }, { t: 'CP' }, { t: 'S', len: 40 },
      { t: 'T', ang: -70, r: 120, bank: 18 },
      { t: 'CP' }, { t: 'S', len: 70 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  thread: {
    name: 'Thread Walk',
    at: [PARK.x + 238, 26, PARK.z - 680], yaw: 0, // the track's middle near the park's
    pieces: [
      { t: 'S', len: 120 },
      { t: 'T', ang: -26.3, r: 170, bank: 14 }, { t: 'CP' }, { t: 'T', r: 170, bank: 14, ang: -33.7 },
      { t: 'S', len: 90 }, { t: 'CP' }, { t: 'S', len: 30 },
      { t: 'T', ang: 44.7, r: 180, bank: 12 }, { t: 'CP' }, { t: 'T', r: 180, bank: 12, ang: 5.3 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      // up onto the thread: a narrow beam with rails
      { t: 'S', len: 50, pitch: 9 },
      { t: 'S', len: 110, hw: 3.4 },
      { t: 'S', len: 60, pitch: 0, hw: 3.4 },
      { t: 'CP' },
      // a corkscrew down round a giant pompom
      { t: 'T', ang: -204.8, r: 48, bank: 26, pitch: -5, deco: 'pompom' }, { t: 'CP' }, { t: 'T', r: 48, bank: 26, ang: -155.2 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      // a speed pad into a loop
      { t: 'S', len: 40, pad: true },
      { t: 'L', r: 16, shift: 18 },
      { t: 'S', len: 40 },
      // two jumps over the thread's gaps, on a wide road (the loop's shift leaves the car off centre)
      { t: 'S', len: 30, pitch: 7, hw: 9 },
      { t: 'G', len: 22, v: 42, hw: 9 },
      { t: 'S', len: 60, pitch: 5, hw: 9 },
      { t: 'G', len: 22, v: 42, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'CP' },
      // a long sweeper with its edges open, a straight, then a jump and a bend
      { t: 'T', ang: -65.5, r: 150, bank: 16, rails: false }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, rails: false, ang: -34.5 },
      { t: 'S', len: 100, rails: false }, { t: 'CP' }, { t: 'S', rails: false, len: 20 },
      { t: 'S', len: 160, rails: false },
      { t: 'S', len: 60, pitch: 6 },
      { t: 'G', len: 24, v: 44, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'T', ang: 24.8, r: 90, bank: 22 }, { t: 'CP' }, { t: 'T', r: 90, bank: 22, ang: 75.2 },
      { t: 'S', len: 120, rails: false },
      { t: 'CP' },
      // the last bend and the run in
      { t: 'T', ang: 130, r: 70, bank: 28 },
      { t: 'S', len: 20 }, { t: 'CP' }, { t: 'S', len: 80 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  gate: {
    name: 'Speed Gate',
    at: [PARK.x - 560, 26, PARK.z - 640], yaw: 0, // the track's middle near the park's
    pieces: [
      // a long run-up, then three gaps that each need more speed than the last
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 150, pad: true },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 20, v: 38 },
      { t: 'S', len: 20, pitch: 0 }, { t: 'CP' }, { t: 'S', len: 40 },
      { t: 'T', ang: 70, r: 80, bank: 14 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 200, pad: true },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 26, v: 44 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'T', ang: -55.9, r: 80, bank: 14 }, { t: 'CP' }, { t: 'T', r: 80, bank: 14, ang: -14.1 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'S', len: 30, pitch: 9 },
      { t: 'G', len: 34, v: 48 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'L', r: 18, shift: 18 },
      { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'S', len: 60 },
      { t: 'T', ang: 21.7, r: 150, bank: 16, rails: false }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, rails: false, ang: 43.8 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, rails: false, ang: 24.5 },
      { t: 'S', len: 120 },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 24, v: 42, hw: 9 },
      { t: 'S', len: 70, pitch: 0, hw: 9 }, { t: 'CP' }, { t: 'S', hw: 9, len: 30 },
      { t: 'T', ang: -56.6, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: -33.4 },
      { t: 'S', len: 60 },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 30, v: 46, hw: 9 },
      { t: 'CP' }, { t: 'S', len: 120, pitch: 0, hw: 9 },
      { t: 'T', ang: 29.8, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: 60.2 },
      { t: 'S', len: 20 }, { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  double: {
    name: 'Double Trouble',
    at: [PARK.x - 120, 26, PARK.z - 430], yaw: 0, // the track's middle near the park's
    pieces: [
      // a double jump: a medium speed clears both gaps, too slow misses the first, too fast overshoots the island
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 20, v: 40 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 20, v: 42 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      { t: 'T', ang: 80, r: 70, bank: 16 },
      { t: 'S', len: 80 },
      { t: 'S', len: 20, pad: true }, { t: 'CP' }, { t: 'S', len: 180 },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 26, v: 46 },
      { t: 'CP' }, { t: 'S', len: 60, pitch: 0 },
      { t: 'L', r: 16, shift: 17 },
      { t: 'S', len: 60 },
      { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'T', ang: -51.1, r: 140, bank: 16 }, { t: 'CP' }, { t: 'T', r: 140, bank: 16, ang: -38.9 },
      { t: 'S', len: 100 },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 20, v: 40, hw: 9 },
      { t: 'S', len: 20, pitch: 5, hw: 9 },
      { t: 'G', len: 20, v: 42, hw: 9 },
      { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'T', ang: 14.7, r: 140, bank: 16, rails: false }, { t: 'CP' }, { t: 'T', r: 140, bank: 16, rails: false, ang: 68.3 }, { t: 'CP' }, { t: 'T', r: 140, bank: 16, rails: false, ang: 7 },
      { t: 'S', len: 100, rails: false },
      { t: 'S', len: 40, pitch: 10 }, { t: 'S', len: 40, pitch: -10 }, { t: 'S', len: 20, pitch: 0 }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'T', ang: -63.8, r: 140, bank: 16 }, { t: 'CP' }, { t: 'T', r: 140, bank: 16, ang: -26.2 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  crest: {
    name: 'Crest Control',
    at: [PARK.x + 520, 26, PARK.z - 610], yaw: 0, // the track's middle near the park's
    pieces: [
      // two steep climbs, each with a crest the car has to take at a controlled speed
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 200, pad: true },
      { t: 'S', len: 20, pitch: 22 }, { t: 'CP' }, { t: 'S', len: 90 },
      { t: 'S', len: 110, pitch: -2 },
      { t: 'S', len: 80, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 120 },
      { t: 'S', len: 100, pitch: 26 }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'S', len: 50, pitch: -24 },
      { t: 'S', len: 90, pitch: 0 },
      { t: 'T', ang: -44.7, r: 60, bank: 18 }, { t: 'CP' }, { t: 'T', r: 60, bank: 18, ang: -45.3 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 180, pad: true },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 22, v: 40 },
      { t: 'CP' }, { t: 'S', len: 60, pitch: 0 },
      { t: 'L', r: 16, shift: 18 },
      { t: 'S', len: 50 },
      { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'T', ang: -44.7, r: 160, bank: 14, rails: false }, { t: 'CP' }, { t: 'T', r: 160, bank: 14, rails: false, ang: -35.3 },
      { t: 'S', len: 100, rails: false },
      { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'T', ang: 44.7, r: 160, bank: 14 }, { t: 'CP' }, { t: 'T', r: 160, bank: 14, ang: 35.3 },
      { t: 'S', len: 60, pitch: 16 },
      { t: 'S', len: 40, pitch: -8 },
      { t: 'CP' }, { t: 'S', len: 60, pitch: 0 },
      { t: 'S', len: 50, pitch: 20 },
      { t: 'S', len: 30, pitch: -6 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'S', len: 80 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  twin: {
    name: 'Twin Gaps',
    at: [PARK.x + 60, 26, PARK.z - 560], yaw: 0, // the track's middle near the park's
    pieces: [
      // two double jumps back to back, the second with a faster window, then a loop
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 120, pad: true },
      { t: 'CP' }, { t: 'T', ang: 90, r: 45, bank: 16 },
      { t: 'S', len: 110 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 22, v: 43 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 22, v: 45 },
      { t: 'S', len: 20, pitch: 0 }, { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 80, pad: true }, { t: 'CP' }, { t: 'S', len: 160 },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 24, v: 47 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 24, v: 49 },
      { t: 'S', len: 80, pitch: 0 },
      { t: 'T', ang: 12.8, r: 70, bank: 18 }, { t: 'CP' }, { t: 'T', r: 70, bank: 18, ang: 87.2 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 180, pad: true }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'S', len: 20 }, { t: 'CP' }, { t: 'S', len: 40 },
      { t: 'T', ang: 53.6, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: 36.4 },
      { t: 'S', len: 80 },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 22, v: 42, hw: 9 },
      { t: 'S', len: 22, pitch: 5, hw: 9 },
      { t: 'G', len: 22, v: 42, hw: 9 },
      { t: 'S', len: 60, pitch: 0, hw: 9 },
      { t: 'T', ang: -11.8, r: 150, bank: 16, rails: false }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, rails: false, ang: -47.8 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, rails: false, ang: -30.4 },
      { t: 'S', len: 100, rails: false },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 24, v: 44, hw: 9 },
      { t: 'S', len: 40, pitch: 0, hw: 9 }, { t: 'CP' }, { t: 'S', hw: 9, len: 20 },
      { t: 'T', ang: 59.6, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: 30.4 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  summit: {
    name: 'Summit Control',
    at: [PARK.x + 420, 26, PARK.z - 420], yaw: 0, // the track's middle near the park's
    pieces: [
      // a steep climb over a tight crest, with no pad so the car arrives slow enough to take the top; then a double jump and a loop
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 220 },
      { t: 'CP' }, { t: 'S', len: 120, pitch: 24 },
      { t: 'S', len: 60, pitch: -20 },
      { t: 'S', len: 40, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'CP' }, { t: 'T', ang: 90, r: 45, bank: 16 },
      { t: 'S', len: 120 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 22, v: 43 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 22, v: 45 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      { t: 'T', ang: -90, r: 70, bank: 18 },
      { t: 'S', len: 80, pad: true }, { t: 'CP' }, { t: 'S', len: 40 },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'CP' }, { t: 'S', len: 60 },
      { t: 'T', ang: -47.7, r: 150, bank: 16, rails: false }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, rails: false, ang: -42.3 },
      { t: 'S', len: 60, rails: false },
      { t: 'S', len: 20, pitch: 14 }, { t: 'CP' }, { t: 'S', len: 40 },
      { t: 'S', len: 60, pitch: 22 },
      { t: 'S', len: 30, pitch: -10 },
      { t: 'S', len: 90, pitch: 0 }, { t: 'CP' }, { t: 'S', len: 20 },
      { t: 'T', ang: 59.6, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: 30.4 },
      { t: 'S', len: 80 },
      { t: 'S', len: 30, pitch: 6, hw: 9 },
      { t: 'G', len: 26, v: 44, hw: 9 },
      { t: 'CP' }, { t: 'S', len: 80, pitch: 0, hw: 9 },
      { t: 'T', ang: -41.7, r: 150, bank: 16 }, { t: 'CP' }, { t: 'T', r: 150, bank: 16, ang: -48.3 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  triple: {
    name: 'Triple Trouble',
    at: [PARK.x - 360, 26, PARK.z - 540], yaw: 0, // the track's middle near the park's
    pieces: [
      // a triple jump: three gaps with two short islands, so the speed has to stay in a narrow window all the way through
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 120, pad: true },
      { t: 'T', ang: 90, r: 45, bank: 16 },
      { t: 'S', len: 110 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 22, v: 43 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 22, v: 45 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 22, v: 46 },
      { t: 'S', len: 80, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 200, pad: true },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  gatekeep: {
    name: 'Gate Keeper',
    at: [PARK.x + 300, 26, PARK.z - 560], yaw: 0, // the track's middle near the park's
    pieces: [
      // three gaps that need more speed each time, each after a turn
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 200, pad: true },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 26, v: 44 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'T', ang: 80, r: 70, bank: 16 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 30, v: 46 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'T', ang: -80, r: 70, bank: 16 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 240, pad: true },
      { t: 'S', len: 30, pitch: 9 },
      { t: 'G', len: 36, v: 48 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  climbdrop: {
    name: 'Summit Drop',
    at: [PARK.x - 620, 26, PARK.z - 450], yaw: 0, // the track's middle near the park's
    pieces: [
      // a long steep climb that slows the car, a tight crest it has to take under control, a drop, then a gap
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'S', len: 150, pitch: 26 },
      { t: 'S', len: 50, pitch: -22 },
      { t: 'S', len: 70, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 170, pad: true },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 26, v: 46 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'T', ang: -90, r: 60, bank: 18 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 200, pad: true },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  loopline: {
    name: 'Loop Relay',
    at: [PARK.x + 600, 26, PARK.z - 380], yaw: 0, // the track's middle near the park's
    pieces: [
      // a loop, a double jump, then a second loop
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 200, pad: true },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 22, v: 43 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 22, v: 45 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      { t: 'T', ang: 90, r: 70, bank: 16 },
      { t: 'S', len: 120, pad: true },
      { t: 'L', r: 16, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  },
  finale: {
    name: 'Grand Finale',
    at: [PARK.x - 60, 26, PARK.z - 780], yaw: 0, // the track's middle near the park's
    pieces: [
      // everything in one run: a crest, a double jump, a controlled crest, a gap and a loop
      { t: 'S', len: 80 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'S', len: 110, pitch: 22 },
      { t: 'S', len: 110, pitch: -2 },
      { t: 'S', len: 80, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 120, pad: true },
      { t: 'T', ang: 90, r: 45, bank: 16 },
      { t: 'S', len: 110 },
      { t: 'S', len: 30, pitch: 7 },
      { t: 'G', len: 22, v: 43 },
      { t: 'S', len: 20, pitch: 0 },
      { t: 'G', len: 22, v: 45 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'CP' },
      { t: 'S', len: 120 },
      { t: 'S', len: 120, pitch: 26 },
      { t: 'S', len: 50, pitch: -24 },
      { t: 'S', len: 90, pitch: 0 },
      { t: 'T', ang: -90, r: 60, bank: 18 },
      { t: 'S', len: 60 },
      { t: 'CP' },
      { t: 'S', len: 220, pad: true },
      { t: 'S', len: 30, pitch: 8 },
      { t: 'G', len: 26, v: 46 },
      { t: 'S', len: 60, pitch: 0 },
      { t: 'L', r: 18, shift: 18 },
      { t: 'S', len: 60 },
      { t: 'FIN' },
      { t: 'S', len: 200 }
    ]
  }
};



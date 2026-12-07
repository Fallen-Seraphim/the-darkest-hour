import unittest
from unittest.mock import patch

import delarey_build as d


class DelareyInteriorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.interiors = d.load_interiors()
        cls.known = {entry[0] for entries in cls.interiors.values() for entry in entries}

    def test_paste_preserves_layout_rotation_and_overlays(self):
        worlds = [d.Delarey(self.known), d.Delarey(self.known)]
        for level, world in enumerate(worlds):
            world.paste_interiors(self.interiors, level)
        for name, (x0, y0, _, _), (tx, ty), _, _ in d.INTERIORS:
            level = d.INTERIOR_SOURCES.get(name, ('box.yml', '8364', 0))[2]
            actual = [(proto, x, y, rot) for proto, x, y, rot, _, _ in worlds[level].ents]
            for proto, x, y, rot in self.interiors[name]:
                self.assertTrue(any(p == proto and abs(px - (tx + x - x0)) < 1e-6 and
                                    abs(py - (ty + y - y0)) < 1e-6 and r == rot
                                    for p, px, py, r in actual))
        actual = [(proto, x, y, rot) for proto, x, y, rot, _, _ in worlds[0].ents]
        self.assertIn(('MedicalBed', -102.5, -94.5, 0.0), actual)
        self.assertIn(('BedsheetMedical', -102.5, -94.5, 0.0), actual)

    def test_rejects_colliding_furniture(self):
        world = d.Delarey(self.known)
        world.ent('Table', -103, -98)
        with self.assertRaisesRegex(ValueError, 'Cannot place Table in ward'):
            world.paste_interiors(self.interiors)

    def test_rejects_interior_that_does_not_fit(self):
        first = d.INTERIORS[0]
        too_small = (first[0], first[1], first[2], (-104, -98, -104, -98), first[4])
        with patch.object(d, 'INTERIORS', (too_small,) + d.INTERIORS[1:]):
            with self.assertRaisesRegex(ValueError, 'does not fit'):
                d.Delarey(self.known).paste_interiors(self.interiors)


if __name__ == '__main__':
    unittest.main()

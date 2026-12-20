from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch
import hashlib
import unittest
import download


class DownloadTests(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.folder = Path(tmp.name)
        self.part = self.folder / "GWENT-0.9.24.3.432.zip.part"
        config = patch.multiple(download, SIZE=6, SHA256=hashlib.sha256(b"abcdef").hexdigest())
        config.start()
        self.addCleanup(config.stop)

    def response(self, data, start=None):
        reply = BytesIO(data)
        reply.url = download.URL
        reply.status = 206 if start is not None else 200
        reply.headers = {"Content-Range": f"bytes {start}-5/6"}
        return patch.object(download, "urlopen", return_value=reply)

    def test_resume_and_cached(self):
        self.part.write_bytes(b"abc")
        with self.response(b"def", 3) as request:
            result = download.fetch(self.folder)
            self.assertEqual(request.call_args.args[0].get_header("Range"), "bytes=3-")
            self.assertEqual(download.fetch(self.folder), result)
            self.assertEqual(request.call_count, 1)
            self.assertEqual(result.read_bytes(), b"abcdef")

    def test_cancel_and_restart(self):
        cancel = self.folder / "cancel"
        cancel.touch()
        with self.response(b"abcdef"), self.assertRaises(InterruptedError):
            download.fetch(self.folder, cancel)
        with self.response(b"abc"), self.assertRaises(ValueError):
            download.fetch(self.folder)
        with self.response(b"abcdef"):
            self.assertEqual(download.fetch(self.folder).read_bytes(), b"abcdef")

    def test_invalid(self):
        self.part.write_bytes(b"abc")
        with self.response(b"cdef", 2), self.assertRaises(ValueError):
            download.fetch(self.folder)
        with self.response(b"bad", 3), self.assertRaises(ValueError):
            download.fetch(self.folder)
        self.assertFalse(self.part.with_suffix("").exists())


if __name__ == "__main__":
    unittest.main()

"""Offline manual LARP replacement used by the portable launcher."""
import csv
import hashlib
import mmap
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parent
LIMIT = 256 * 1024**2

def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def verify_larp(path, original_name):
    if Path(original_name).suffix.casefold() != ".exe" or not path.is_file() or not 256 <= path.stat().st_size <= LIMIT:
        raise ValueError("请选择已解压的 LARP EXE（不要拖 ZIP 或文件夹）。")
    with path.open("rb") as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as data:
        offset, = struct.unpack_from("<I", data, 0x3c)
        if data[:2] != b"MZ" or offset < 64 or offset+26 > len(data) or data[offset:offset+4] != b"PE\0\0":
            raise ValueError("这不是有效的 Windows EXE。")
        machine, = struct.unpack_from("<H", data, offset+4)
        flags, optional = struct.unpack_from("<HH", data, offset+22)
        if machine != 0x8664 or not flags & 2 or flags & 0x2000 or optional != 0x20b:
            raise ValueError("请选择 LARP 的 Windows x64 EXE，不是 DLL 或其他平台版本。")
        name = Path(original_name).stem.casefold()
        named = re.search(r"(?<![a-z])larp(?![a-z])",name) is not None
        markers = (b"LARP_PIPELINE", b"LARP_PROMPTS", b"LARP_CONTROLS", b"larp.exe", b"larp-gpu", b"larp_gpu")
        matched = sum(data.find(key)>=0 for key in markers)
        if not (named or matched >= 2):
            raise ValueError("文件名和程序标记都无法识别为 LARP；请拖原包里的 larp.exe。")

def idle():
    exe = Path(os.environ["SystemRoot"]) / "System32" / "tasklist.exe"
    report = subprocess.run([str(exe), "/FO", "CSV", "/NH"], check=True, capture_output=True, timeout=10)
    if any(row and row[0].strip().casefold() in ("larp.exe","game_scarlett_master.exe")
           for row in csv.reader(report.stdout.decode("ascii","ignore").splitlines())):
        raise ValueError("请先退出游戏和预热，再拖入文件。")

def plain(path):
    if path.is_symlink() or getattr(path.stat(follow_symlinks=False),"st_file_attributes",0)&1024:
        raise ValueError("目录或 EXE 是链接，未替换。")

def main():
    print("先退出游戏和预热。把已解压的 LARP EXE 拖进窗口，回车即替换。")
    raw = input("EXE 路径（直接回车取消）：").strip().strip('"')
    if not raw:
        return
    given = Path(raw)
    candidate = given.resolve()
    verify_larp(candidate, given.name)
    bindir = ROOT/"bin"
    active = bindir/"larp.exe"
    plain(bindir)
    plain(active)
    idle()
    try:
        lock = (bindir/".larp-exe-update.lock").open("xb")
    except FileExistsError:
        raise ValueError("另一个更新窗口正在使用便携包；关闭后再试。") from None
    try:
        old_digest = digest(active)
        if digest(candidate) == old_digest:
            print("EXE 已相同，无需替换。")
            return
        with tempfile.TemporaryDirectory(prefix=".larp-exe-",dir=bindir) as tmp:
            stage = Path(tmp)
            new, old = stage/"incoming.exe", stage/"previous.exe"
            shutil.copyfile(candidate, new)
            verify_larp(new, given.name)
            if digest(new) != digest(candidate):
                raise ValueError("复制时来源文件有变化，未替换。")
            shutil.copyfile(active,old)
            if digest(old)!=old_digest or digest(active)!=old_digest:
                raise ValueError("现有 EXE 刚被改动，请再试。")
            idle()
            backup_dir=ROOT/"update-backup"
            backup_dir.mkdir(exist_ok=True)
            plain(backup_dir)
            os.replace(old,backup_dir/"larp.previous.exe")
            os.replace(new,active)
        print("替换完成：只更换了 larp.exe。")
    finally:
        lock.close()
        (bindir/".larp-exe-update.lock").unlink(missing_ok=True)

if __name__ == "__main__":
    try:
        main()
    except (Exception, KeyboardInterrupt) as exc:
        print(f"未完成：{exc}")
        raise SystemExit(1)

"""Shim: republic + imperial RSI live in build_space_turret_rsi.py."""
import pathlib
import runpy

runpy.run_path(str(pathlib.Path(__file__).with_name("build_space_turret_rsi.py")), run_name="__main__")

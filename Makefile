CLANG_SOURCES := $(shell find Assets experiments -name '*.cs' -not -path '*/.venv/*') Assets/Plugins/iOS/ParamonLaunch.mm
SWIFT := native/Package.swift native/Sources native/Tests
PYTHON := scripts/stages scripts/encode_motion.py scripts/generate_actors.py scripts/actor_paint.py scripts/actors_ocean.py scripts/actors_orbit.py scripts/actors_regalia.py scripts/rival_eyes.py scripts/rival_silhouettes.py scripts/rival_personality.py scripts/portrait_relief.py $(wildcard scripts/render_*.py) scripts/texture_report.py scripts/verify_assets.py scripts/verify_balance.py scripts/verify-ruby experiments/notebooks
RUFF := uvx ruff@0.17.6

.PHONY: verify format lint test

verify: lint test

format:
	clang-format -i $(CLANG_SOURCES)
	swiftformat $(SWIFT) --swiftversion 6.0 --trailing-commas never
	$(RUFF) format $(PYTHON)

lint:
	clang-format --dry-run --Werror $(CLANG_SOURCES)
	swiftformat $(SWIFT) --swiftversion 6.0 --trailing-commas never --lint
	swiftlint lint $(SWIFT)
	$(RUFF) format --check $(PYTHON)
	$(RUFF) check $(PYTHON)

test:
	python3 scripts/verify_assets.py
	python3 scripts/verify_balance.py
	scripts/verify-ruby
	scripts/editor Verify || { tail -100 Logs/Verify.log; exit 1; }
	grep '戦闘検証' Logs/Verify.log
	cd native && xcb -scheme ParamonNetwork -destination 'platform=macOS' test

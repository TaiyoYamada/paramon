CS := $(shell find Assets experiments -name '*.cs' -not -path '*/.venv/*')
SWIFT := native/Package.swift native/Sources native/Tests
PYTHON := scripts/stages scripts/encode_motion.py scripts/generate_actors.py scripts/render_badges.py scripts/render_app_icon.py scripts/render_elements.py scripts/render_fader.py scripts/render_hangar.py scripts/render_header.py scripts/render_keys.py scripts/render_mark.py scripts/verify_assets.py scripts/verify_balance.py scripts/verify-ruby experiments/notebooks
RUFF := uvx ruff@0.17.6

.PHONY: verify format lint test

verify: lint test

format:
	clang-format -i $(CS)
	swiftformat $(SWIFT) --swiftversion 6.0 --trailing-commas never
	$(RUFF) format $(PYTHON)

lint:
	clang-format --dry-run --Werror $(CS)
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

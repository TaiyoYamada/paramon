CLANG_SOURCES := $(shell find Assets experiments -name '*.cs' -not -path '*/.venv/*') Assets/Plugins/iOS/ParamonLaunch.mm
SWIFT := native/Package.swift native/Sources native/Tests
PYTHON := $(wildcard scripts/stages scripts/render_*.py) scripts/encode_motion.py scripts/texture_report.py scripts/verify_assets.py scripts/verify_balance.py scripts/verify-ruby experiments/notebooks
RUFF := uvx ruff@0.17.6
XCODEBUILD ?= xcb

.PHONY: verify ci format lint test data battle network

verify: lint test

ci: lint data network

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

test: data battle network

data:
	python3 scripts/verify_assets.py
	python3 scripts/verify_balance.py
	scripts/verify-ruby

# Unity は欠けた .meta を作り直すので、アセットの検証を先に済ませる。
battle: data
	scripts/editor Verify || { tail -100 Logs/Verify.log; exit 1; }
	grep '戦闘検証' Logs/Verify.log

network:
	cd native && $(XCODEBUILD) -scheme ParamonNetwork -destination 'platform=macOS' test

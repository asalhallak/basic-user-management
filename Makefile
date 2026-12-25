.PHONY: help check-deps install install-ef setup db-up db-down db-logs db-reset migrate run-api run-frontend build-api build-frontend lint-frontend test-api test-frontend test build ci clean status verify verify-api health token

# Aligns with Microsoft.EntityFrameworkCore 5.0.x in UserManagement.DataAccess.EFCore.
DOTNET_EF_VERSION := 5.0.17

help: ## Show available targets
	@grep -E '^[a-zA-Z0-9_-]+:.*##' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*## "}; {printf "  %-16s %s\n", $$1, $$2}'

check-deps: ## Verify Docker, .NET, Node.js, npm, and curl; warn on SDK/Node version or missing dotnet-ef
	./scripts/check-deps.sh

install: install-ef ## Install npm packages, restore .NET dependencies, and ensure dotnet-ef is available
	cd front-end && npm install
	cd UserManagementAPI && dotnet restore

install-ef: ## Install or update the dotnet-ef global tool to match EF Core 5 (DOTNET_EF_VERSION)
	@installed="$$(dotnet tool list -g 2>/dev/null | awk '/^[[:space:]]*dotnet-ef[[:space:]]/{print $$2; exit}')"; \
	if [ -z "$$installed" ]; then \
		echo "Installing dotnet-ef $(DOTNET_EF_VERSION) global tool..."; \
		dotnet tool install --global dotnet-ef --version $(DOTNET_EF_VERSION); \
	elif [ "$$installed" != "$(DOTNET_EF_VERSION)" ]; then \
		echo "Updating dotnet-ef from $$installed to $(DOTNET_EF_VERSION)..."; \
		dotnet tool update --global dotnet-ef --version $(DOTNET_EF_VERSION); \
	else \
		echo "OK: dotnet-ef $(DOTNET_EF_VERSION) already installed"; \
	fi

setup: db-up migrate ## Start the database and apply migrations (first-time setup)

db-up: ## Start the SQL Server container (docker compose up -d)
	docker compose up -d

db-down: ## Stop the SQL Server container
	docker compose down

db-logs: ## Follow SQL Server container logs (useful when migrations fail)
	docker compose logs -f db

db-reset: ## Wipe the database volume and re-apply migrations
	docker compose down -v
	$(MAKE) setup

run-api: ## Run the ASP.NET Core API (blocks; http://localhost:5000)
	cd UserManagementAPI/UserManagement.API && dotnet run

run-frontend: ## Run the Angular dev server (blocks; http://localhost:4200; sets NODE_OPTIONS on Node 17+)
	./scripts/npm-front-end.sh start

migrate: ## Wait for SQL Server (wait-for-db.sh), then apply EF Core migrations; tune wait with WAIT_FOR_DB_ATTEMPTS / WAIT_FOR_DB_INTERVAL
	./scripts/wait-for-db.sh
	@for i in 1 2 3; do \
		if cd UserManagementAPI/UserManagement.DataAccess.EFCore && \
		   dotnet ef database update --startup-project ../UserManagement.API; then \
			exit 0; \
		fi; \
		echo "  migration attempt $$i failed; retrying in 5s..."; \
		sleep 5; \
	done; \
	echo "FAIL: migrations did not succeed after 3 attempts"; \
	exit 1

build-api: ## Build the .NET solution
	cd UserManagementAPI && dotnet build

build-frontend: ## Production build of the Angular app (sets NODE_OPTIONS on Node 17+ per .nvmrc)
	./scripts/npm-front-end.sh run build

lint-frontend: ## Run TSLint on the Angular project (ng lint; sets NODE_OPTIONS on Node 17+)
	./scripts/npm-front-end.sh run lint

test-api: ## Run .NET unit and integration tests (AuthController, UsersController, AuthService, JwtHelper, UsersService, HTTP pipeline)
	cd UserManagementAPI && dotnet test --verbosity normal

test-frontend: ## Run Angular unit tests once (ChromeHeadless; sets NODE_OPTIONS on Node 17+)
	./scripts/npm-front-end.sh test -- --watch=false --browsers=ChromeHeadless

test: test-api test-frontend ## Run all unit tests (API + front end)

build: build-api build-frontend ## Build API and front end

ci: ## Run the same build steps as GitHub Actions CI (no database required)
	cd UserManagementAPI && dotnet restore && dotnet build --no-restore && dotnet test --no-build --verbosity normal
	./scripts/npm-front-end.sh ci
	./scripts/npm-front-end.sh run build
	./scripts/npm-front-end.sh test -- --watch=false --browsers=ChromeHeadless

clean: ## Remove build artifacts (dotnet bin/obj and front-end dist)
	cd UserManagementAPI && dotnet clean
	rm -rf front-end/dist

status: ## Show whether database, API, and front end are running
	./scripts/status.sh

verify: ## Run full stack smoke checks (database, API, front end)
	./scripts/verify-stack.sh

verify-api: ## Run API-only smoke checks (set SKIP_FRONTEND=1)
	SKIP_FRONTEND=1 ./scripts/verify-stack.sh

health: ## Ping GET /health on the local API (expects plain-text Healthy)
	./scripts/health.sh

token: ## GET /health, then print a JWT from login (for curl or manual testing)
	./scripts/get-token.sh

# Shared defaults for scripts/ smoke helpers and `make token`.
# Override any value via the environment before invoking a script.
#
# Keep AUTH_USER and AUTH_PASSWORD aligned with AuthService.DevUserName and
# AuthService.DevPassword in UserManagementAPI/UserManagement.API/Services/AuthService.cs.

: "${API_URL:=http://localhost:5000}"
: "${AUTH_USER:=admin}"
: "${AUTH_PASSWORD:=123456789}"
: "${FRONTEND_URL:=http://localhost:4200}"
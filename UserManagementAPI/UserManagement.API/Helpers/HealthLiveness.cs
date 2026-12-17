namespace UserManagementAPI.Helpers
{
    /// <summary>
    /// Plain-text liveness responses for <c>GET /health</c>.
    /// Keep aligned with <c>scripts/defaults.sh</c> (<c>HEALTH_LIVENESS_*</c> including <c>HEALTH_LIVENESS_CONTENT_TYPE</c>, <c>check_api_liveness</c>), <c>scripts/health.sh</c>,
    /// <c>scripts/verify-stack.sh</c>, <c>docs/environment-variables.md</c>, <c>docs/glossary.md</c>, <c>docs/code-map.md</c>, <c>docs/solution-structure.md</c>, and <c>docs/api-responses.md#health-liveness</c>.
    /// </summary>
    public static class HealthLiveness
    {
        /// <summary>Response body when all registered health checks pass (HTTP 200).</summary>
        public const string HealthyBody = "Healthy";

        /// <summary>Response body when any registered health check fails (HTTP 503).</summary>
        public const string UnhealthyBody = "Unhealthy";

        /// <summary><c>Content-Type</c> header for <c>GET /health</c> responses.</summary>
        public const string ContentType = "text/plain";
    }
}
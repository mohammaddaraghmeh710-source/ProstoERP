using System.Text.Json;

namespace ProstoERP.Contracts.Common.Contracts.Data;

public sealed record SharedFilterRequest(string Field, OperatorFilter Operator, JsonElement Value);

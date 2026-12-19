// Adapted from AgileAI's InMemoryToolRegistry (MIT).
// Upstream: https://github.com/kklldog/AgileAI
// Copyright (c) 2026 AgileAI contributors. See licenses/AgileAI-MIT.txt.

using System;
using System.Collections.Generic;

namespace DevOS.Agent
{
    public sealed class ToolRegistry
    {
        private readonly Dictionary<string, IAgentTool> _tools =
            new Dictionary<string, IAgentTool>(StringComparer.OrdinalIgnoreCase);

        public void Register(IAgentTool tool)
        {
            if (tool == null) throw new ArgumentNullException(nameof(tool));
            if (string.IsNullOrWhiteSpace(tool.Name))
                throw new ArgumentException("Tool name is required.", nameof(tool));
            if (_tools.ContainsKey(tool.Name))
                throw new InvalidOperationException("A tool with this name is already registered: " + tool.Name);

            _tools.Add(tool.Name, tool);
        }

        public bool TryGetTool(string name, out IAgentTool tool)
        {
            return _tools.TryGetValue(name ?? string.Empty, out tool);
        }

        public IList<IAgentTool> GetAllTools()
        {
            return new List<IAgentTool>(_tools.Values).AsReadOnly();
        }
    }
}

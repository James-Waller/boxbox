using BoxBox.Domain.Updates;

namespace BoxBox.Domain.Changes;

public union SessionChange(SessionStart, SessionUpdate);

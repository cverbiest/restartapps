# CLAUDE.md

## Project wiki: the agent's main knowledge

`llm-wiki/` is an LLM-maintained wiki about this project, written by the agent for itself:
decisions (with permanent/temporary status), hard-won solutions (what was tried and failed),
features, components and concepts. It is the first place to look for project knowledge and takes
priority over `docs/memory/`.

- Read its catalog at the start of a session: @llm-wiki/index.md
- Before changing a feature or its design, read the related pages under
  `llm-wiki/wiki/decisions/` and `wiki/features/`. Don't undo a decision marked permanent without
  asking; for a temporary one, check whether its end trigger has happened.
- Before debugging, check `llm-wiki/wiki/solutions/` for the same area: don't retry an approach
  that is already recorded as failed.
- During normal coding work, don't edit the wiki. After a change is committed, suggest
  "update the wiki" so it gets ingested by the wiki's own workflow (`llm-wiki/CLAUDE.md`).
- Precedence: the code wins over the wiki, and the wiki wins over `docs/memory/`. The exception is
  a memory written or changed after the wiki's last ingest (see `llm-wiki/log.md`): it is newer
  and holds until the next ingest. Mention any difference you find.

## Project memory: the inbox for new facts

`docs/memory/` holds new facts and working agreements until the wiki ingests them. It lives in the
repo, not in the per-machine Claude memory folder, so it is the same on every computer.

- Its index: @docs/memory/MEMORY.md
- Save new memories there: one fact per file with the usual frontmatter (`name`, `description`,
  `metadata.type`), plus one line in `docs/memory/MEMORY.md`. Update an existing file rather than
  adding a duplicate; delete one that turns out to be wrong.
- Memory changes are part of the working tree like any other change: don't commit them before the
  user has reviewed them.

## No employer- or environment-specific names

Code, tests, docs, examples and the wiki use placeholders or fictional names, never real ones from
the machine this is developed on: the fictional company Contoso (`contoso.local`, domain
`CONTOSO`), `example.com`, user `alex`, hosts like `dev-host-01`, `rds01`, `demo01`, VPN
`contoso-vpn`. That covers the employer's name, internal host names, domains, IP addresses, network
and VPN names, share paths, user names, colleagues and customers. The `LICENSE` copyright line is
the author's, not an example, and stays.

## User guide

`docs/user/` is the user guide: one page per tab or feature, screenshots made in a clean Windows (the screenshot VM or Windows Sandbox)
from the fictional demo data in `docs/user/demo/`. How to update it: `docs/user/MAINTAINING.md`.

- The guide is brought up to date when a release is made, not with each feature: text, the demo
  data when a feature has settings, the shot list in `tools/docs/screenshots.psd1`, and the
  screenshots. Don't touch it during feature work unless asked.
- Take screenshots with `tools/docs/Update-Screenshots.ps1`; never on this PC's own desktop, which
  shows real hosts, networks and workspaces.

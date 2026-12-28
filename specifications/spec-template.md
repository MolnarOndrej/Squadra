# Squadra <feature in a few words>

Template for a specification. Copy it to `<topic>-spec.md`, fill every section, and delete this paragraph and any section hint that remains. Write in the game's vocabulary and describe behavior, not code. Name a type or file only where a decision depends on it, such as a shared part's owner.

## Problem Statement

What the player (or the mission author, or the developer) can't do or gets wrong today, from their side.

## Solution

What changes for them, in a few sentences.

## User Stories

A numbered list covering every part of the feature, each as: As a <player / mission author / developer>, I want <behavior>, so that <benefit>.

## Implementation Decisions

The decisions that were agreed, grouped by topic. Always include these two subsections. Write "None" when one doesn't apply.

### Shared parts and their users

Every part this change touches that more than one feature uses, found as AGENTS.md > Changing a shared part describes. For each one: its owner, every user, and how each user is brought along, or why something that only looks alike stays apart.

### Order of work

The behavior-preserving refactor steps that come first, then the feature steps. Each step leaves the tests passing.

## Testing Decisions

Which behavior is tested, in which feature's `Tests`, and the existing tests to follow. Test behavior through the rule assembly's public surface, not its internals. Also list what can only be checked by playing, and in which scenes.

## Out of Scope

What was decided against or left for later. Anything worth doing later also goes into `docs/backlog.md` with its reason.

## Assumptions to Validate

What was assumed and still needs checking by playing or measuring.

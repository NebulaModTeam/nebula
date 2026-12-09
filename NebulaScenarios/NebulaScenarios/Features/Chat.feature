Feature: Chat

  Scenario: CH01 messages and whispers reach the right players
    Given a new game with host, client A and client B
    When host says "hello from the host"
    Then client A receives "hello from the host" from host
    And client B receives "hello from the host" from host
    When client A says "hello from A"
    Then host receives "hello from A" from client A
    And client B receives "hello from A" from client A
    When host whispers "psst to A" to client A
    Then client A receives the whisper "psst to A" from host
    When client A whispers "psst to B" to client B
    Then client B receives the whisper "psst to B" from client A
    And client B receives no message with "psst to A"
    And host receives no message with "psst to B"
    And no peer logged an error

  # Links to places the observer has not loaded: its click must do nothing worse than point there.
  Scenario Outline: CH03 a chat link to a place the observer has not loaded
    Given a new game with host and client A
    And <observer> is at <where>
    When <actor> shares a link to <target>
    Then <observer> receives a message with "navigate"
    When <observer> clicks the link in its chat
    Then the navigation of <observer> points to a place
    When <observer> right-clicks the link in its chat
    And <observer> shuts the starmap
    Then no peer logged an error

    Examples:
      | actor    | observer | where           | target         |
      | host     | client A | the home planet | another planet |
      | host     | client A | another planet  | another star   |
      | client A | host     | the home planet | another star   |
      | client A | host     | another planet  | another planet |

  Scenario Outline: CH03 a chat link to a point on a planet the observer has not loaded
    Given a new game with host and client A
    And <observer> is at <where>
    When <actor> shares a link to a point on <target>
    Then <observer> receives a message with "navigate"
    When <observer> clicks the link in its chat
    And <observer> right-clicks the link in its chat
    Then no peer logged an error

    Examples:
      | actor    | observer | where           | target         |
      | host     | client A | the home planet | another star   |
      | client A | host     | the home planet | another planet |

  # Valid and invalid arguments of every command; a command must answer and not throw. Admin login needs a dedicated server.
  @fix:c0736d66
  Scenario Outline: CH02 chat commands answer valid and invalid input
    Given a new game with host and client A
    When <actor> types the commands:
      | command               | type                | text                      |
      | /help                 | CommandOutputMessage | Known commands            |
      | /help who             | CommandOutputMessage | Aliases                   |
      | /help nosuchcommand   | CommandErrorMessage  | was not found             |
      | /nosuchcommand        | CommandUsageMessage  | Unknown command           |
      | /who                  | CommandOutputMessage | clientA                   |
      | /whisper              | CommandUsageMessage  | Invalid usage             |
      | /whisper nobody hello | -                    | not found                 |
      | /info                 | CommandOutputMessage | info:                     |
      | /info full            | CommandOutputMessage | Mods installed            |
      | /navigate             | -                    | -                         |
      | /navigate clear       | CommandOutputMessage | navigation cleared        |
      | /navigate 999999      | CommandErrorMessage  | Failed to start           |
      | /navigate player 99   | CommandErrorMessage  | Failed to start           |
      | /system               | CommandOutputMessage | Delta Sagittae            |
      | /system Nowhere       | CommandOutputMessage | Could not find given star |
      | /server               | CommandUsageMessage  | Invalid usage             |
      | /server nosuchverb    | CommandUsageMessage  | Unknown command           |
      | /playerdata           | CommandUsageMessage  | Invalid usage             |
      | /playerdata load      | CommandUsageMessage  | Invalid usage             |
      | /dev                  | CommandUsageMessage  | Invalid usage             |
      | /clear                | -                    | -                         |
    Then no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

  # The message a mistyped command gets names what to type instead.
  Scenario Outline: CH02 usage messages name the arguments
    Given a new game with host and client A
    When <actor> types the commands:
      | command      | type                | text               |
      | /whisper     | CommandUsageMessage | <player> <message> |
      | /server      | CommandUsageMessage | login <password>   |
      | /playerdata  | CommandUsageMessage | load <hashString>  |
    Then no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

  # The command reads the name after "player" without checking that there is one.
  Scenario Outline: CH02 navigate to a player without a name
    Given a new game with host and client A
    When <actor> types the commands:
      | command          | type                | text            |
      | /navigate player | CommandErrorMessage | Failed to start |
    Then no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

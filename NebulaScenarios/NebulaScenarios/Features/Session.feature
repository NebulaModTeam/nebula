Feature: Session

  # The second example is the host's second new game, so the first game's player saves must be gone.
  @fix:e30fdda0
  Scenario Outline: SE01 join a new game
    Given a new game with <peers>
    Then all peers agree
    And every peer shows one chat window and one minimap name per other player
    And no peer logged an error

    Examples:
      | peers                       |
      | host and client A           |
      | host, client A and client B |

  # Neither may wait on the other's join forever, and each must see the other.
  @fix:8807f769 @fix:e1a98350
  Scenario: SE03 two clients join at the same time
    Given a new game with host
    When client A and client B join at the same time
    Then all peers agree
    And every peer shows one chat window and one minimap name per other player
    And no peer logged an error

  # The tech is unlocked while client A is away, so its bonuses must come with the rejoin.
  @fix:987fae54 @fix:be76bac3
  Scenario: SE08 leave and rejoin
    Given a new game with host, client A and client B
    And client A has 5 Tesla towers
    And client A stands 30 m east
    When client A leaves
    And the Mecha Core is unlocked
    And client A rejoins
    Then client A is back where it left
    And all peers agree
    And every peer shows one chat window and one minimap name per other player
    And no inventory changed
    And no peer logged an error

  # Each client must get its own items and place back, also when they return in the other order.
  Scenario: SE09 two clients rejoin
    Given a new game with host, client A and client B
    And client A has 5 Tesla towers
    And client B has 1 Assembling machine Mk.I
    And client A stands 30 m east
    And client B stands 30 m north
    When client A leaves
    And client B leaves
    And client B rejoins
    And client A rejoins
    Then client A is back where it left
    And client B is back where it left
    And all peers agree
    And every peer shows one chat window and one minimap name per other player
    And no inventory changed
    And no peer logged an error

  # The host refuses a connection while it lets another player in; the refused player joins again once it is in.
  Scenario: SE11 a client joins while the host lets another one in
    Given a new game with host
    When client B joins while the host lets client A in
    Then all peers agree
    And every peer shows one chat window and one minimap name per other player
    And no peer logged an error

  # A save of a built game, hosted again, must come to a joining client as it was saved.
  Scenario: SE10 a client joins a hosted save
    Given a new game with host
    And the Assembling machine Mk.I is unlocked
    And host has 1 Assembling machine Mk.I
    And host has built an Assembling machine Mk.I 10 m east
    And the host saves the game as "SE10"
    And the host hosts the saved game "SE10"
    When client A joins
    And every peer takes a screenshot named "SE10"
    Then all peers agree
    And there is 1 Assembling machine Mk.I
    And no peer logged an error

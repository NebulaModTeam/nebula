Feature: Session

  Scenario Outline: SE01 join a new game
    Given a new game with <peers>
    Then all peers agree
    And every peer shows one chat window and one minimap name per other player
    And no peer logged an error

    Examples:
      | peers                       |
      | host and client A           |
      | host, client A and client B |

  # The tech is unlocked while client A is away, so its bonuses must come with the rejoin.
  @fix:987fae54 @fix:c2e85cde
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

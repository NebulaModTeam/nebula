Feature: Session

  Scenario: SE01 join a new game
    Given a new game with host and client A
    Then all peers agree
    And no peer logged an error

  # The tech is unlocked while client A is away, so its bonuses must come with the rejoin.
  @fix:987fae54 @fix:c2e85cde
  Scenario: SE08 leave and rejoin
    Given a new game with host and client A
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

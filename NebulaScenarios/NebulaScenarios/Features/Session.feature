Feature: Session

  Scenario: SE01 join a new game
    Given a new game with host and client A
    Then all peers agree
    And no peer logged an error

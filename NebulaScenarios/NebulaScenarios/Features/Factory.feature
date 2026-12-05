Feature: Factory

  @fix:2c40d06b
  Scenario Outline: FA02 build through prebuild and construction drones
    Given a new game with host and client A
    And the Tesla tower is unlocked
    And <actor> has 1 Tesla tower
    When <actor> builds a Tesla tower 8 m east
    Then all peers agree
    And <actor> used 1 Tesla tower
    And no other inventory changed
    And all prebuilds are built
    And all peers agree
    And no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

  @fix:6b52240a
  Scenario Outline: FA06 dismantle refunds only the actor
    Given a new game with host and client A
    And the Tesla tower is unlocked
    And <builder> has 1 Tesla tower
    And <builder> has built a Tesla tower 8 m east
    When <actor> dismantles the Tesla tower
    Then <actor> got 1 Tesla tower back
    And no other inventory changed
    And all peers agree
    And no peer logged an error

    Examples:
      | builder  | actor    |
      | host     | host     |
      | client A | client A |
      | host     | client A |

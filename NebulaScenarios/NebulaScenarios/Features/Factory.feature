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
